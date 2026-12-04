using System.Globalization;
using System.Security.Cryptography.X509Certificates;

using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.RateLimiting;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Infrastructure.Cache;
using AeroUrl.Infrastructure.Messaging;
using AeroUrl.Infrastructure.Persistence;
using AeroUrl.Infrastructure.Security;
using AeroUrl.Infrastructure.ShortCodes;

using Microsoft.AspNetCore.DataProtection;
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

        public const string RabbitMqConnectionName = "RabbitMq";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            AddPersistence(services, configuration);
            AddCache(services, configuration);
            AddShortCodes(services, configuration);
            AddMessaging(services, configuration);

            // Session cookie keys in PostgreSQL: a restart or a second instance reads the same cookie (T15).
            // Encrypted with a certificate kept outside the database: a database leak alone cannot forge cookies.
            X509Certificate2 keyCertificate = DataProtectionCertificate.Load(configuration);

            services.AddDataProtection()
                .SetApplicationName("AeroUrl")
                .PersistKeysToDbContext<AeroUrlDbContext>()
                .ProtectKeysWithCertificate(keyCertificate)
                .UnprotectKeysWithAnyCertificate(keyCertificate);

            return services;
        }

        // What the Worker needs: PostgreSQL and the RabbitMQ address. No Redis and no short code settings.
        public static IServiceCollection AddClickProcessing(this IServiceCollection services, IConfiguration configuration)
        {
            AddPersistence(services, configuration);

            services.AddSingleton(new RabbitMqOptions
            {
                ConnectionUri = ReadRabbitMqUri(configuration),
                ClientName = "aerourl-worker"
            });

            return services;
        }

        private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = GetRequiredConnectionString(configuration, PostgresConnectionName);

            services.AddDbContext<AeroUrlDbContext>(options => options.UseNpgsql(connectionString));

            // Scoped: one instance per request, the same lifetime as the DbContext.
            services.AddScoped<IShortUrlRepository, ShortUrlRepository>();
            services.AddScoped<IClickCounter, ClickCounter>();
            services.AddScoped<IUserRepository, UserRepository>();
        }

        private static void AddCache(IServiceCollection services, IConfiguration configuration)
        {
            string connectionString = GetRequiredConnectionString(configuration, RedisConnectionName);

            // Singleton: the multiplexer is designed to be shared by the whole application.
            // The connection opens on first use, not at startup.
            services.AddSingleton<IConnectionMultiplexer>(serviceProvider => ConnectionMultiplexer.Connect(connectionString));

            string section = UrlCacheOptions.SectionName;

            UrlCacheOptions urlCacheOptions = new UrlCacheOptions
            {
                TimeToLive = ReadPositiveTimeSpan(configuration, section + ":TimeToLive", "1.00:00:00"),
                NotFoundTimeToLive = ReadPositiveTimeSpan(configuration, section + ":NotFoundTimeToLive", "00:01:00"),
                OperationTimeout = ReadPositiveTimeSpan(configuration, section + ":OperationTimeout", "00:00:00.500")
            };

            services.AddSingleton(urlCacheOptions);

            // Singleton: only uses the shared multiplexer. Never throws on Redis failure (T20).
            services.AddSingleton<IUrlCache, RedisUrlCache>();

            // Singleton: only uses the shared multiplexer; INCR is atomic in Redis.
            services.AddSingleton<IIdGenerator, RedisIdGenerator>();

            // Singleton: like the other Redis services, it only uses the shared multiplexer.
            services.AddSingleton(ReadRateLimitOptions(configuration));
            services.AddSingleton<IShortenRateLimiter, RedisShortenRateLimiter>();
        }

        private static RateLimitOptions ReadRateLimitOptions(IConfiguration configuration)
        {
            string section = RateLimitOptions.SectionName;

            if (!int.TryParse(configuration[section + ":PermitLimit"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int permitLimit)
                || permitLimit <= 0)
            {
                throw new InvalidOperationException($"{section}:PermitLimit is missing or invalid. Use a whole number, for example 10.");
            }

            if (!TimeSpan.TryParse(configuration[section + ":Window"], CultureInfo.InvariantCulture, out TimeSpan window)
                || window <= TimeSpan.Zero)
            {
                throw new InvalidOperationException($"{section}:Window is missing or invalid. Use the format hh:mm:ss, for example 00:01:00.");
            }

            string? keySecret = configuration[section + ":KeySecret"];

            if (string.IsNullOrEmpty(keySecret) || keySecret.Length < RateLimitOptions.MinKeySecretLength)
            {
                throw new InvalidOperationException(
                    $"{section}:KeySecret must have at least {RateLimitOptions.MinKeySecretLength} characters. Set it with dotnet user-secrets.");
            }

            return new RateLimitOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                KeySecret = keySecret
            };
        }

        private static void AddMessaging(IServiceCollection services, IConfiguration configuration)
        {
            RabbitMqOptions options = new RabbitMqOptions
            {
                ConnectionUri = ReadRabbitMqUri(configuration),
                ClientName = "aerourl-api"
            };

            // Singleton: one in-memory queue shared by every request and read by the background publisher.
            ClickEventChannel channel = new ClickEventChannel();
            services.AddSingleton(channel);
            services.AddSingleton<IClickEventQueue>(channel);

            // Singleton: keeps one RabbitMQ connection open for the whole application.
            services.AddSingleton(options);
            services.AddSingleton<RabbitMqClickPublisher>();
        }

        private static Uri ReadRabbitMqUri(IConfiguration configuration)
        {
            string connectionString = GetRequiredConnectionString(configuration, RabbitMqConnectionName);

            if (!Uri.TryCreate(connectionString, UriKind.Absolute, out Uri? connectionUri)
                || (connectionUri.Scheme != "amqp" && connectionUri.Scheme != "amqps"))
            {
                throw new InvalidOperationException(
                    $"ConnectionStrings:{RabbitMqConnectionName} must be an amqp:// or amqps:// address.");
            }

            return connectionUri;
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

        private static TimeSpan ReadPositiveTimeSpan(IConfiguration configuration, string key, string example)
        {
            string? value = configuration[key];

            if (!TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out TimeSpan timeSpan) || timeSpan <= TimeSpan.Zero)
            {
                throw new InvalidOperationException(
                    $"{key} is missing or invalid. Use the format d.hh:mm:ss.fff, for example {example}.");
            }

            return timeSpan;
        }
    }
}