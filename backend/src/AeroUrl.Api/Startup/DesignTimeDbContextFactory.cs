using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AeroUrl.Api.Startup
{
    // Used only by the EF tools: "dotnet ef" and the migration bundle of the Docker image (T27).
    // It needs only the Postgres connection, so the container that applies migrations never receives
    // the OAuth secrets, the certificate or the Redis settings.
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AeroUrlDbContext>
    {
        public const string ConnectionKey = "ConnectionStrings:Postgres";

        public AeroUrlDbContext CreateDbContext(string[] args)
        {
            // Same sources as the Api, in the same order: user-secrets (local), environment (Docker), arguments.
            IConfiguration configuration = new ConfigurationBuilder()
                .AddUserSecrets<DesignTimeDbContextFactory>(optional: true)
                .AddEnvironmentVariables()
                .AddCommandLine(args)
                .Build();

            string? connectionString = configuration[ConnectionKey];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"{ConnectionKey} is not configured. Set it with dotnet user-secrets or the ConnectionStrings__Postgres variable.");
            }

            DbContextOptions<AeroUrlDbContext> options = new DbContextOptionsBuilder<AeroUrlDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            return new AeroUrlDbContext(options);
        }
    }
}