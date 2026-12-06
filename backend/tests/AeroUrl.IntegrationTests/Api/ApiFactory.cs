using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace AeroUrl.IntegrationTests.Api
{
    // Runs the real Api in memory, with a temporary PostgreSQL, Redis and RabbitMQ for the test class.
    public class ApiFactory : WebApplicationFactory<AeroUrl.Api.Program>, IAsyncLifetime
    {
        public const string PublicBaseUrl = "https://aero.test/";

        // Public test alphabet (Sqids default). The real one stays in user-secrets.
        private const string TestAlphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

        private readonly RedisContainer _redis = new RedisBuilder("redis:8").Build();

        private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4").Build();

        // Virtual: a second Api instance (SecondApiInstanceFactory) points to the same services.
        public virtual string PostgresConnectionString
        {
            get { return _postgres.GetConnectionString(); }
        }

        public virtual string RedisConnectionString
        {
            get { return _redis.GetConnectionString(); }
        }

        public virtual string RabbitMqConnectionString
        {
            get { return StartsRabbitMq ? _rabbitMq.GetConnectionString() : "amqp://guest:guest@127.0.0.1:1/"; }
        }

        // False: RabbitMQ points to a closed port, as if it were down.
        protected virtual bool StartsRabbitMq
        {
            get { return true; }
        }

        public async Task InitializeAsync()
        {
            await Task.WhenAll(
                _postgres.StartAsync(),
                _redis.StartAsync(),
                StartsRabbitMq ? _rabbitMq.StartAsync() : Task.CompletedTask);

            DbContextOptions<AeroUrlDbContext> options = new DbContextOptionsBuilder<AeroUrlDbContext>()
                .UseNpgsql(_postgres.GetConnectionString())
                .Options;

            using (AeroUrlDbContext context = new AeroUrlDbContext(options))
            {
                await context.Database.MigrateAsync();
            }
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await DisposeAsync();
            await _postgres.DisposeAsync();
            await _redis.DisposeAsync();
            await _rabbitMq.DisposeAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // "Testing" skips appsettings.Development.json and the developer's user-secrets.
            builder.UseEnvironment("Testing");

            builder.UseSetting("ConnectionStrings:Postgres", PostgresConnectionString);
            builder.UseSetting("ConnectionStrings:Redis", RedisConnectionString);
            builder.UseSetting("ConnectionStrings:RabbitMq", RabbitMqConnectionString);
            builder.UseSetting("ShortCode:Alphabet", TestAlphabet);
            builder.UseSetting("PublicBaseUrl", PublicBaseUrl);
            builder.UseSetting("Authentication:Google:ClientId", "test-google-id");
            builder.UseSetting("Authentication:Google:ClientSecret", "test-google-secret");
            builder.UseSetting("Authentication:GitHub:ClientId", "test-github-id");
            builder.UseSetting("Authentication:GitHub:ClientSecret", "test-github-secret");
            builder.UseSetting("DataProtection:Certificate", TestCertificates.DataProtectionPfxBase64);
            builder.UseSetting("DataProtection:CertificatePassword", TestCertificates.Password);
            builder.UseSetting("RateLimit:KeySecret", "test-secret-with-at-least-32-characters!");

            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IStartupFilter, TestClientIpStartupFilter>();
                services.AddSingleton<IStartupFilter, TestSignInStartupFilter>();
            });
        }
    }
}