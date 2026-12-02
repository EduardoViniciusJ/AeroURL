using AeroUrl.Infrastructure.Cache;

using StackExchange.Redis;

namespace AeroUrl.IntegrationTests.Cache
{
    public class RedisMemoryPolicyTests : IClassFixture<LimitedRedisFixture>
    {
        private const int CachedUrls = 10_000;

        private readonly LimitedRedisFixture _fixture;

        public RedisMemoryPolicyTests(LimitedRedisFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task MemoryFull_VolatileLru_KeepsCounterAndEvictsCache()
        {
            IDatabase database = _fixture.Connection.GetDatabase();
            RedisUrlCache cache = new RedisUrlCache(
                _fixture.Connection,
                new UrlCacheOptions { TimeToLive = TimeSpan.FromHours(1) });

            // The counter has no time to live, like next_id in production.
            await database.StringSetAsync("next_id", 500);

            // About 10 MB of cached URLs, far above the 4 MB limit.
            string longUrl = "https://example.com/" + new string('a', 1_000);
            IEnumerable<Task> writes = Enumerable.Range(1, CachedUrls)
                .Select(number => cache.SetAsync("code" + number, longUrl));
            await Task.WhenAll(writes);

            RedisValue counter = await database.StringGetAsync("next_id");
            long keysInRedis = await _fixture.Connection.GetServers()[0].DatabaseSizeAsync();

            Assert.Equal(500, (long)counter);
            Assert.True(keysInRedis - 1 < CachedUrls, $"No cache key was evicted ({keysInRedis} keys).");
        }
    }
}