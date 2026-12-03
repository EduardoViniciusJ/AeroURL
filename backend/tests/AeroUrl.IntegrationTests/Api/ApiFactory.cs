using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace AeroUrl.IntegrationTests.Api
{
    // Runs the real Api in memory, with a temporary PostgreSQL and Redis for the test class.
    public class ApiFactory : WebApplicationFactory<AeroUrl.Api.Program>, IAsyncLifetime
    {
        public const string PublicBaseUrl = "https://aero.test/";

        // Public test alphabet (Sqids default). The real one stays in user-secrets.
        private const string TestAlphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

        private readonly RedisContainer _redis = new RedisBuilder("redis:8").Build();

        public async Task InitializeAsync()
        {
            await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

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
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // "Testing" skips appsettings.Development.json and the developer's user-secrets.
            builder.UseEnvironment("Testing");

            builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
            builder.UseSetting("ShortCode:Alphabet", TestAlphabet);
            builder.UseSetting("PublicBaseUrl", PublicBaseUrl);
            builder.UseSetting("RateLimit:KeySecret", "test-secret-with-at-least-32-characters!");

            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, TestClientIpStartupFilter>());
        }
    }
}