using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Testcontainers.PostgreSql;

namespace AeroUrl.IntegrationTests.Api
{
    // Real PostgreSQL, but Redis points to a closed port: the cache is down.
    public class RedisDownApiFactory : WebApplicationFactory<AeroUrl.Api.Program>, IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

        public string PostgresConnectionString
        {
            get { return _postgres.GetConnectionString(); }
        }

        public async Task InitializeAsync()
        {
            await _postgres.StartAsync();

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
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", "127.0.0.1:1,abortConnect=false,connectTimeout=1000");
            builder.UseSetting("ConnectionStrings:RabbitMq", "amqp://guest:guest@127.0.0.1:1/");
            builder.UseSetting("ShortCode:Alphabet", "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789");
            builder.UseSetting("PublicBaseUrl", ApiFactory.PublicBaseUrl);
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

                // Signing in only needs PostgreSQL, so the owner's routes can be tested with Redis down (T29).
                services.AddSingleton<IStartupFilter, TestSignInStartupFilter>();
            });
        }
    }
}