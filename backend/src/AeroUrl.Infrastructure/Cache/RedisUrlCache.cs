using AeroUrl.Application.Abstractions.Caching;

using StackExchange.Redis;

namespace AeroUrl.Infrastructure.Cache
{
    public class RedisUrlCache : IUrlCache
    {
        private const string KeyPrefix = "url:";

        private readonly IConnectionMultiplexer _redis;

        private readonly TimeSpan _timeToLive;

        public RedisUrlCache(IConnectionMultiplexer redis, UrlCacheOptions options)
        {
            if (options.TimeToLive <= TimeSpan.Zero)
            {
                throw new InvalidOperationException(
                    "UrlCache:TimeToLive must be greater than zero. Set it in appsettings.json.");
            }

            _redis = redis;
            _timeToLive = options.TimeToLive;
        }

        public async Task<string?> GetAsync(string shortCode)
        {
            IDatabase database = _redis.GetDatabase();

            // GETEX: reads the value and resets the time to live in one atomic command.
            RedisValue value = await database.StringGetSetExpiryAsync(BuildKey(shortCode), _timeToLive);

            if (value.IsNull)
            {
                return null;
            }

            return value.ToString();
        }

        public async Task SetAsync(string shortCode, string originalUrl)
        {
            IDatabase database = _redis.GetDatabase();

            await database.StringSetAsync(BuildKey(shortCode), originalUrl, _timeToLive);
        }

        public async Task RemoveAsync(string shortCode)
        {
            IDatabase database = _redis.GetDatabase();

            await database.KeyDeleteAsync(BuildKey(shortCode));
        }

        private static string BuildKey(string shortCode)
        {
            return KeyPrefix + shortCode;
        }
    }
}