using System.Globalization;

using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Infrastructure.Cache;
using AeroUrl.Infrastructure.Persistence;
using AeroUrl.Infrastructure.ShortCodes;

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
            AddShortCodes(services, configuration);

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

            // Singleton: only uses the shared multiplexer; INCR is atomic in Redis.
            services.AddSingleton<IIdGenerator, RedisIdGenerator>();
        }

        private static void AddShortCodes(IServiceCollection services, IConfiguration configuration)
        {
            ShortCodeOptions shortCodeOptions = new ShortCodeOptions
            {
                Alphabet = ReadAlphabet(configuration),
                MinLength = ReadMinLength(configuration)
            };

            // Singleton: the encoder has no state after it is created.
            services.AddSingleton(shortCodeOptions);
            services.AddSingleton<IShortCodeEncoder, SqidsShortCodeEncoder>();
        }

        private static string ReadAlphabet(IConfiguration configuration)
        {
            string key = ShortCodeOptions.SectionName + ":Alphabet";
            string? alphabet = configuration[key];

            if (string.IsNullOrWhiteSpace(alphabet))
            {
                throw new InvalidOperationException(
                    $"{key} is not configured. Set it with dotnet user-secrets.");
            }

            return alphabet;
        }

        private static int ReadMinLength(IConfiguration configuration)
        {
            string key = ShortCodeOptions.SectionName + ":MinLength";
            string? value = configuration[key];

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int minLength) || minLength < 0)
            {
                throw new InvalidOperationException(
                    $"{key} is missing or invalid. Use a whole number, for example 6.");
            }

            return minLength;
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