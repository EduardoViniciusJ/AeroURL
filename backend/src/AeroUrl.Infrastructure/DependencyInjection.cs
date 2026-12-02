using AeroUrl.Core.Features.UrlShortening;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AeroUrl.Infrastructure
{
    public static class DependencyInjection
    {
        public const string PostgresConnectionName = "Postgres";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            string? connectionString = configuration.GetConnectionString(PostgresConnectionName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:Postgres is not configured. Set it with dotnet user-secrets.");
            }

            services.AddDbContext<AeroUrlDbContext>(options => options.UseNpgsql(connectionString));

            // Scoped: one instance per request, the same lifetime as the DbContext.
            services.AddScoped<IShortUrlRepository, ShortUrlRepository>();

            return services;
        }
    }
}