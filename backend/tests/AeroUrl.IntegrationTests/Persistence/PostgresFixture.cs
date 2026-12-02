using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Testcontainers.PostgreSql;

namespace AeroUrl.IntegrationTests.Persistence
{
    // Starts one temporary PostgreSQL for the whole test class and applies the migrations.
    public class PostgresFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

        private DbContextOptions<AeroUrlDbContext> _options = null!;

        public async Task InitializeAsync()
        {
            await _container.StartAsync();

            _options = new DbContextOptionsBuilder<AeroUrlDbContext>()
                .UseNpgsql(_container.GetConnectionString())
                .Options;

            using (AeroUrlDbContext context = CreateContext())
            {
                await context.Database.MigrateAsync();
            }
        }

        public async Task DisposeAsync()
        {
            await _container.DisposeAsync();
        }

        // Each call returns a new context, like a new request in the API.
        public AeroUrlDbContext CreateContext()
        {
            return new AeroUrlDbContext(_options);
        }
    }
}