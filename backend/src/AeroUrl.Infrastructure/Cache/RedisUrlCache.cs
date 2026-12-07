using AeroUrl.Application.Abstractions.Caching;

using Microsoft.Extensions.Logging;

using StackExchange.Redis;

namespace AeroUrl.Infrastructure.Cache
{
    public class RedisUrlCache : IUrlCache
    {
        public const string KeyPrefix = "url:";

        // Never a valid URL (UrlRules only accepts http and https), so it cannot clash with a stored link.
        public const string NotFoundMark = "!not-found";

        private static readonly string GetUrlScript = EmbeddedScripts.Load("get-url.lua");

        private readonly IConnectionMultiplexer _redis;

        private readonly UrlCacheOptions _options;

        private readonly ILogger<RedisUrlCache> _logger;

        public RedisUrlCache(IConnectionMultiplexer redis, UrlCacheOptions options, ILogger<RedisUrlCache> logger)
        {
            if (options.TimeToLive <= TimeSpan.Zero
                || options.NotFoundTimeToLive <= TimeSpan.Zero
                || options.OperationTimeout <= TimeSpan.Zero)
            {
                throw new InvalidOperationException(
                    "UrlCache:TimeToLive, NotFoundTimeToLive and OperationTimeout must be greater than zero.");
            }

            _redis = redis;
            _options = options;
            _logger = logger;
        }

        public async Task<UrlCacheLookup> GetAsync(string shortCode)
        {
            try
            {
                IDatabase database = _redis.GetDatabase();

                RedisResult result = await database.ScriptEvaluateAsync(
                        GetUrlScript,
                        new RedisKey[] { BuildKey(shortCode) },
                        new RedisValue[] { (long)_options.TimeToLive.TotalMilliseconds, NotFoundMark })
                    .WaitAsync(_options.OperationTimeout);

                if (result.IsNull)
                {
                    return UrlCacheLookup.Miss();
                }

                string value = result.ToString();

                return value == NotFoundMark ? UrlCacheLookup.NotFound() : UrlCacheLookup.Found(value);
            }
            catch (Exception exception) when (IsCacheFailure(exception))
            {
                LogFailure("read", exception);

                return UrlCacheLookup.Unavailable();
            }
        }

        public async Task SetAsync(string shortCode, string originalUrl)
        {
            await WriteAsync(shortCode, originalUrl, _options.TimeToLive);
        }

        public async Task SetNotFoundAsync(string shortCode)
        {
            await WriteAsync(shortCode, NotFoundMark, _options.NotFoundTimeToLive);
        }

        public async Task<bool> RemoveAsync(string shortCode)
        {
            try
            {
                IDatabase database = _redis.GetDatabase();

                await database.KeyDeleteAsync(BuildKey(shortCode)).WaitAsync(_options.OperationTimeout);

                return true;
            }
            catch (Exception exception) when (IsCacheFailure(exception))
            {
                LogFailure("remove", exception);

                return false;
            }
        }

        public static string BuildKey(string shortCode)
        {
            return KeyPrefix + shortCode;
        }

        private async Task WriteAsync(string shortCode, string value, TimeSpan timeToLive)
        {
            try
            {
                IDatabase database = _redis.GetDatabase();

                await database.StringSetAsync(BuildKey(shortCode), value, timeToLive).WaitAsync(_options.OperationTimeout);
            }
            catch (Exception exception) when (IsCacheFailure(exception))
            {
                LogFailure("write", exception);
            }
        }

        // Redis down (RedisException), slow (TimeoutException from WaitAsync or RedisTimeoutException).
        private static bool IsCacheFailure(Exception exception)
        {
            return exception is RedisException || exception is TimeoutException;
        }

        // Only the operation and the error type: no short code and no URL in the log.
        private void LogFailure(string operation, Exception exception)
        {
            _logger.LogWarning(
                "URL cache {Operation} failed ({ErrorType}); continuing without the cache.",
                operation,
                exception.GetType().Name);
        }
    }
}