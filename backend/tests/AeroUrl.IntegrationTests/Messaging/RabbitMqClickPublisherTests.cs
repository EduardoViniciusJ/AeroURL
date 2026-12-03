using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Infrastructure.Messaging;

using DotNet.Testcontainers.Containers;

using RabbitMQ.Client;

using Testcontainers.RabbitMq;

namespace AeroUrl.IntegrationTests.Messaging
{
    public class RabbitMqClickPublisherTests : IAsyncLifetime
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4").Build();

        public Task InitializeAsync()
        {
            return _rabbitMq.StartAsync();
        }

        public Task DisposeAsync()
        {
            return _rabbitMq.DisposeAsync().AsTask();
        }

        [Fact]
        public async Task Publish_StoresPersistentJsonMessageInTheQueue()
        {
            ClickEvent clickEvent = new ClickEvent(Guid.CreateVersion7(Now), "nTIB08", Now);

            await using (RabbitMqClickPublisher publisher = CreatePublisher(_rabbitMq.GetConnectionString()))
            {
                await publisher.PublishAsync(clickEvent, CancellationToken.None);
            }

            List<BasicGetResult> messages = await RabbitMqTestReader.TakeAsync(
                _rabbitMq.GetConnectionString(), ClickEventTopology.Queue, 1, TimeSpan.FromSeconds(5));

            BasicGetResult message = Assert.Single(messages);
            Assert.True(ClickEventSerializer.TryDeserialize(message.Body.Span, out ClickEvent? received));
            Assert.Equal(clickEvent.EventId, received!.EventId);
            Assert.Equal("nTIB08", received.ShortCode);
            Assert.Equal(2, (int)message.BasicProperties.DeliveryMode);
            Assert.Equal(clickEvent.EventId.ToString(), message.BasicProperties.MessageId);
        }

        [Fact]
        public async Task Publish_DeclaresQuorumQueuesWithDeadLetter()
        {
            await using (RabbitMqClickPublisher publisher = CreatePublisher(_rabbitMq.GetConnectionString()))
            {
                await publisher.PublishAsync(new ClickEvent(Guid.NewGuid(), "abc123", Now), CancellationToken.None);
            }

            ExecResult main = await _rabbitMq.ExecAsync(new[]
            {
                "rabbitmqctl", "list_queues", "--quiet", "--no-table-headers", "name", "type", "arguments"
            });

            Assert.Contains(ClickEventTopology.Queue + "\tquorum", main.Stdout);
            Assert.Contains(ClickEventTopology.DeadLetterQueue + "\tquorum", main.Stdout);
            Assert.Contains("x-dead-letter-exchange", main.Stdout);
            Assert.Contains("x-delivery-limit", main.Stdout);
        }

        [Fact]
        public async Task Publish_RabbitMqDown_ThrowsAndWorksAgainAfterReset()
        {
            await using (RabbitMqClickPublisher down = CreatePublisher("amqp://guest:guest@127.0.0.1:1/"))
            {
                await Assert.ThrowsAnyAsync<Exception>(
                    () => down.PublishAsync(new ClickEvent(Guid.NewGuid(), "abc123", Now), CancellationToken.None));
            }

            await using (RabbitMqClickPublisher publisher = CreatePublisher(_rabbitMq.GetConnectionString()))
            {
                await publisher.PublishAsync(new ClickEvent(Guid.NewGuid(), "abc123", Now), CancellationToken.None);
                await publisher.ResetAsync();
                await publisher.PublishAsync(new ClickEvent(Guid.NewGuid(), "abc123", Now), CancellationToken.None);
            }

            List<BasicGetResult> messages = await RabbitMqTestReader.TakeAsync(
                _rabbitMq.GetConnectionString(), ClickEventTopology.Queue, 2, TimeSpan.FromSeconds(5));

            Assert.Equal(2, messages.Count);
        }

        private static RabbitMqClickPublisher CreatePublisher(string connectionString)
        {
            return new RabbitMqClickPublisher(new RabbitMqOptions
            {
                ConnectionUri = new Uri(connectionString),
                ClientName = "aerourl-test"
            });
        }
    }
}