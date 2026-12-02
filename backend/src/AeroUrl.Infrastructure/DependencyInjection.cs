using System.Globalization;

using AeroUrl.Core.Features.UrlRedirect;
using AeroUrl.Core.Features.UrlShortening;
using AeroUrl.Infrastructure.Cache;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using StackExchange.Redis;

namespace AeroUrl.Infrastructure
{
    public static class DependencyInjection
    {
        public const string PostgresConnectionName = "Postgres";

        public const string RedisConnectionName = "Redis";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            AddPersistence(services, configuration);
            AddCache(services, configuration);

            return services;
        }

        private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = GetRequiredConnectionString(configuration, PostgresConnectionName);

            services.AddDbContext<AeroUrlDbContext>(options => options.UseNpgsql(connectionString));

            // Scoped: one instance per request, the same lifetime as the DbContext.
            services.AddScoped<IShortUrlRepository, ShortUrlRepository>();
        }

        private static void AddCache(IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = GetRequiredConnectionString(configuration, RedisConnectionName);

            // Singleton: the multiplexer is designed to be shared by the whole application.
            // The connection opens on first use, not at startup.
            services.AddSingleton<IConnectionMultiplexer>(serviceProvider => ConnectionMultiplexer.Connect(connectionString));

            UrlCacheOptions urlCacheOptions = new UrlCacheOptions
            {
                TimeToLive = ReadTimeToLive(configuration)
            };

            services.AddSingleton(urlCacheOptions);
            services.AddSingleton<IUrlCache, RedisUrlCache>();
        }

        private static string GetRequiredConnectionString(IConfiguration configuration, string name)
        {
            string? connectionString = configuration.GetConnectionString(name);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"ConnectionStrings:{name} is not configured. Set it in appsettings or with dotnet user-secrets.");
            }

            return connectionString;
        }

        private static TimeSpan ReadTimeToLive(IConfiguration configuration)
        {
            string key = UrlCacheOptions.SectionName + ":TimeToLive";
            string? value = configuration[key];

            if (!TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out TimeSpan timeToLive))
            {
                throw new InvalidOperationException(
                    $"{key} is missing or invalid. Use the format d.hh:mm:ss, for example 1.00:00:00.");
            }

            return timeToLive;
        }
    }
}