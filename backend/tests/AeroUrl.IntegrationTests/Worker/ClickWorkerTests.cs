using System.Text;

using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Messaging;
using AeroUrl.Infrastructure.Persistence;
using AeroUrl.IntegrationTests.Messaging;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

using RabbitMQ.Client;

using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace AeroUrl.IntegrationTests.Worker
{
    // Runs the real Worker (AeroUrl.Worker.Program) against a temporary PostgreSQL and RabbitMQ.
    public class ClickWorkerTests : IAsyncLifetime
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(20);

        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

        private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4").Build();

        public async Task InitializeAsync()
        {
            await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());

            using (AeroUrlDbContext context = CreateContext())
            {
                await context.Database.MigrateAsync();

                context.ShortUrls.Add(new ShortUrl(1, "abc123", "https://example.com/a", Now));
                await context.SaveChangesAsync();
            }
        }

        public async Task DisposeAsync()
        {
            await _postgres.DisposeAsync();
            await _rabbitMq.DisposeAsync();
        }

        [Fact]
        public async Task Worker_StartedAfterTheClicks_ProcessesEverythingThatWaitedInTheQueue()
        {
            // The Worker is not running yet: the messages must wait in the durable queue.
            await PublishAsync(Enumerable.Range(0, 150).Select(_ => NewEvent()).ToList());

            using (IHost worker = await StartWorkerAsync())
            {
                ShortUrl link = await WaitForClicksAsync(150);

                Assert.Equal(150, link.ClickCount);
                Assert.Equal(Now, link.LastClickedAt);

                await worker.StopAsync();
            }
        }

        [Fact]
        public async Task Worker_SameEventDeliveredTwice_CountsItOnce()
        {
            ClickEvent repeated = NewEvent();

            using (IHost worker = await StartWorkerAsync())
            {
                await PublishAsync(new[] { repeated, NewEvent() });
                await WaitForClicksAsync(2);

                // Arrives later, in another batch: the database must still ignore it.
                await PublishAsync(new[] { repeated });
                await Task.Delay(TimeSpan.FromSeconds(2));

                Assert.Equal(2, (await GetLinkAsync()).ClickCount);

                await worker.StopAsync();
            }
        }

        [Fact]
        public async Task Worker_InvalidMessage_GoesToDeadLetterQueueAndValidOnesAreCounted()
        {
            await PublishRawAsync("not a click event");
            await PublishAsync(new[] { NewEvent() });

            using (IHost worker = await StartWorkerAsync())
            {
                await WaitForClicksAsync(1);

                List<BasicGetResult> dead = await RabbitMqTestReader.TakeAsync(
                    _rabbitMq.GetConnectionString(), ClickEventTopology.DeadLetterQueue, 1, WaitLimit);

                BasicGetResult message = Assert.Single(dead);
                Assert.Equal("not a click event", Encoding.UTF8.GetString(message.Body.Span));

                await worker.StopAsync();
            }
        }

        private async Task<IHost> StartWorkerAsync()
        {
            // Command-line settings: "Testing" skips the developer's user-secrets.
            IHost worker = AeroUrl.Worker.Program.CreateHost(new[]
            {
                "--environment=Testing",
                "--ConnectionStrings:Postgres=" + _postgres.GetConnectionString(),
                "--ConnectionStrings:RabbitMq=" + _rabbitMq.GetConnectionString()
            });

            await worker.StartAsync();

            return worker;
        }

        private async Task PublishAsync(IReadOnlyCollection<ClickEvent> events)
        {
            await using (RabbitMqClickPublisher publisher = new RabbitMqClickPublisher(new RabbitMqOptions
            {
                ConnectionUri = new Uri(_rabbitMq.GetConnectionString()),
                ClientName = "aerourl-test"
            }))
            {
                foreach (ClickEvent clickEvent in events)
                {
                    await publisher.PublishAsync(clickEvent, CancellationToken.None);
                }
            }
        }

        private async Task PublishRawAsync(string body)
        {
            ConnectionFactory factory = new ConnectionFactory { Uri = new Uri(_rabbitMq.GetConnectionString()) };

            await using (IConnection connection = await factory.CreateConnectionAsync())
            await using (IChannel channel = await connection.CreateChannelAsync())
            {
                await ClickEventTopology.DeclareAsync(channel, CancellationToken.None);
                await channel.BasicPublishAsync(ClickEventTopology.Exchange, ClickEventTopology.RoutingKey, Encoding.UTF8.GetBytes(body));
            }
        }

        private async Task<ShortUrl> WaitForClicksAsync(long expected)
        {
            DateTime deadline = DateTime.UtcNow + WaitLimit;
            ShortUrl link = await GetLinkAsync();

            while (link.ClickCount < expected && DateTime.UtcNow < deadline)
            {
                await Task.Delay(200);
                link = await GetLinkAsync();
            }

            return link;
        }

        private async Task<ShortUrl> GetLinkAsync()
        {
            using (AeroUrlDbContext context = CreateContext())
            {
                return await context.ShortUrls.AsNoTracking().SingleAsync(shortUrl => shortUrl.ShortCode == "abc123");
            }
        }

        private AeroUrlDbContext CreateContext()
        {
            DbContextOptions<AeroUrlDbContext> options = new DbContextOptionsBuilder<AeroUrlDbContext>()
                .UseNpgsql(_postgres.GetConnectionString())
                .Options;

            return new AeroUrlDbContext(options);
        }

        private static ClickEvent NewEvent()
        {
            return new ClickEvent(Guid.NewGuid(), "abc123", Now);
        }
    }
}