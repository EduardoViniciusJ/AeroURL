using AeroUrl.Application.Abstractions.RateLimiting;
using AeroUrl.Infrastructure.Cache;

using StackExchange.Redis;

namespace AeroUrl.IntegrationTests.Cache
{
    public class RedisShortenRateLimiterTests : IClassFixture<RedisFixture>
    {
        private const string TestSecret = "test-secret-with-at-least-32-characters!";

        private readonly RedisFixture _fixture;

        public RedisShortenRateLimiterTests(RedisFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task TryAcquire_UpToLimit_AllowsThenRejects()
        {
            RedisShortenRateLimiter limiter = CreateLimiter(permitLimit: 10, window: TimeSpan.FromMinutes(1));
            string client = NewClient();

            for (int attempt = 1; attempt <= 10; attempt++)
            {
                Assert.True((await limiter.TryAcquireAsync(client)).IsAllowed);
            }

            RateLimitResult rejected = await limiter.TryAcquireAsync(client);

            Assert.False(rejected.IsAllowed);
            Assert.InRange(rejected.RetryAfter, TimeSpan.FromMilliseconds(1), TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task TryAcquire_DifferentClients_AreCountedSeparately()
        {
            RedisShortenRateLimiter limiter = CreateLimiter(permitLimit: 1, window: TimeSpan.FromMinutes(1));
            string first = NewClient();

            await limiter.TryAcquireAsync(first);

            Assert.False((await limiter.TryAcquireAsync(first)).IsAllowed);
            Assert.True((await limiter.TryAcquireAsync(NewClient())).IsAllowed);
        }

        [Fact]
        public async Task TryAcquire_AfterWindow_AllowsAgain()
        {
            RedisShortenRateLimiter limiter = CreateLimiter(permitLimit: 1, window: TimeSpan.FromSeconds(1));
            string client = NewClient();

            await limiter.TryAcquireAsync(client);
            Assert.False((await limiter.TryAcquireAsync(client)).IsAllowed);

            await Task.Delay(TimeSpan.FromMilliseconds(1_200));

            Assert.True((await limiter.TryAcquireAsync(client)).IsAllowed);
        }

        [Fact]
        public async Task TryAcquire_StoresHashWithTtl_NeverTheIp()
        {
            RedisShortenRateLimiter limiter = CreateLimiter(permitLimit: 10, window: TimeSpan.FromMinutes(1));
            string client = NewClient();

            await limiter.TryAcquireAsync(client);

            string key = limiter.BuildKey(client);
            IDatabase database = _fixture.Connection.GetDatabase();

            Assert.StartsWith(RedisShortenRateLimiter.KeyPrefix, key);
            Assert.DoesNotContain(client, key);
            Assert.Equal(1, (long)await database.StringGetAsync(key));

            TimeSpan? ttl = await database.KeyTimeToLiveAsync(key);
            Assert.NotNull(ttl);
            Assert.InRange(ttl.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task TryAcquire_KeyLostItsTtl_GetsTtlAgain()
        {
            RedisShortenRateLimiter limiter = CreateLimiter(permitLimit: 10, window: TimeSpan.FromMinutes(1));
            string client = NewClient();
            string key = limiter.BuildKey(client);
            IDatabase database = _fixture.Connection.GetDatabase();

            // A key without TTL would block the client forever.
            await database.StringSetAsync(key, 5);

            await limiter.TryAcquireAsync(client);

            Assert.NotNull(await database.KeyTimeToLiveAsync(key));
        }

        [Fact]
        public void BuildKey_DifferentSecrets_GiveDifferentKeys()
        {
            RedisShortenRateLimiter first = CreateLimiter(permitLimit: 10, window: TimeSpan.FromMinutes(1));
            RedisShortenRateLimiter second = new RedisShortenRateLimiter(
                _fixture.Connection,
                new RateLimitOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), KeySecret = new string('x', 40) });

            Assert.NotEqual(first.BuildKey("203.0.113.5"), second.BuildKey("203.0.113.5"));
        }

        [Theory]
        [InlineData(0, 60, 40)]
        [InlineData(10, 0, 40)]
        [InlineData(10, 60, 10)]
        public void Constructor_InvalidOptions_Throws(int permitLimit, int windowSeconds, int secretLength)
        {
            RateLimitOptions options = new RateLimitOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                KeySecret = new string('x', secretLength)
            };

            Assert.ThrowsAny<ArgumentException>(() => new RedisShortenRateLimiter(_fixture.Connection, options));
        }

        private RedisShortenRateLimiter CreateLimiter(int permitLimit, TimeSpan window)
        {
            RateLimitOptions options = new RateLimitOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                KeySecret = TestSecret
            };

            return new RedisShortenRateLimiter(_fixture.Connection, options);
        }

        // A new client per test, so tests do not share counters.
        private static string NewClient()
        {
            return "198.51.100." + Random.Shared.Next(1, 255) + "-" + Guid.NewGuid().ToString("N");
        }
    }
}