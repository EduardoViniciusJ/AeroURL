using System.Security.Cryptography;
using System.Text;

using AeroUrl.Application.Abstractions.RateLimiting;

using StackExchange.Redis;

namespace AeroUrl.Infrastructure.Cache
{
    public class RedisShortenRateLimiter : IShortenRateLimiter
    {
        public const string KeyPrefix = "rate:shorten:";

        private static readonly string RateLimitScript = EmbeddedScripts.Load("rate-limit.lua");

        private readonly IConnectionMultiplexer _redis;

        private readonly RateLimitOptions _options;

        private readonly byte[] _keySecret;

        public RedisShortenRateLimiter(IConnectionMultiplexer redis, RateLimitOptions options)
        {
            if (options.PermitLimit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "PermitLimit must be greater than zero.");
            }

            if (options.Window <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Window must be greater than zero.");
            }

            if (options.KeySecret.Length < RateLimitOptions.MinKeySecretLength)
            {
                throw new ArgumentException(
                    $"KeySecret must have at least {RateLimitOptions.MinKeySecretLength} characters.", nameof(options));
            }

            _redis = redis;
            _options = options;
            _keySecret = Encoding.UTF8.GetBytes(options.KeySecret);
        }

        public async Task<RateLimitResult> TryAcquireAsync(string clientKey)
        {
            IDatabase database = _redis.GetDatabase();

            RedisResult result = await database.ScriptEvaluateAsync(
                RateLimitScript,
                new RedisKey[] { BuildKey(clientKey) },
                new RedisValue[] { (long)_options.Window.TotalMilliseconds });

            RedisResult[] values = (RedisResult[])result!;
            long count = (long)values[0];
            long remainingMilliseconds = (long)values[1];

            if (count <= _options.PermitLimit)
            {
                return RateLimitResult.Allowed();
            }

            return RateLimitResult.Rejected(TimeSpan.FromMilliseconds(remainingMilliseconds));
        }

        // The key holds an HMAC of the client, never the IP itself (AOF writes keys to disk).
        public string BuildKey(string clientKey)
        {
            byte[] hash = HMACSHA256.HashData(_keySecret, Encoding.UTF8.GetBytes(clientKey));

            return KeyPrefix + Convert.ToHexString(hash);
        }
    }
}