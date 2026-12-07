using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Infrastructure.Cache;

using Microsoft.Extensions.Logging.Abstractions;

using StackExchange.Redis;

namespace AeroUrl.IntegrationTests.Cache
{
    public class RedisUrlCacheTests : IClassFixture<RedisFixture>
    {
        private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

        private readonly RedisFixture _fixture;

        private readonly RedisUrlCache _cache;

        public RedisUrlCacheTests(RedisFixture fixture)
        {
            _fixture = fixture;
            _cache = CreateCache(_fixture.Connection, OneHour);
        }

        // Each test uses its own short code, so tests never share a key.

        [Fact]
        public async Task Get_AfterSet_ReturnsFound()
        {
            await _cache.SetAsync("get-after-set", "https://example.com/page");

            UrlCacheLookup lookup = await _cache.GetAsync("get-after-set");

            Assert.Equal(UrlCacheStatus.Found, lookup.Status);
            Assert.Equal("https://example.com/page", lookup.OriginalUrl);
        }

        [Fact]
        public async Task Get_UnknownCode_ReturnsMiss()
        {
            UrlCacheLookup lookup = await _cache.GetAsync("unknown-code");

            Assert.Equal(UrlCacheStatus.Miss, lookup.Status);
            Assert.Null(lookup.OriginalUrl);
        }

        [Fact]
        public async Task Set_NewKey_HasTimeToLive()
        {
            await _cache.SetAsync("new-key", "https://example.com");

            TimeSpan? timeToLive = await Database.KeyTimeToLiveAsync("url:new-key");

            Assert.NotNull(timeToLive);
            Assert.InRange(timeToLive.Value, OneHour - TimeSpan.FromMinutes(1), OneHour);
        }

        [Fact]
        public async Task Get_Found_RenewsTimeToLive()
        {
            await _cache.SetAsync("renew", "https://example.com");
            await Database.KeyExpireAsync("url:renew", TimeSpan.FromSeconds(10));

            await _cache.GetAsync("renew");

            TimeSpan? timeToLive = await Database.KeyTimeToLiveAsync("url:renew");
            Assert.NotNull(timeToLive);
            Assert.True(timeToLive.Value > TimeSpan.FromMinutes(59), $"Time to live was not renewed: {timeToLive}.");
        }

        [Fact]
        public async Task Key_AfterTimeToLive_Expires()
        {
            RedisUrlCache shortLivedCache = CreateCache(_fixture.Connection, TimeSpan.FromSeconds(1));
            await shortLivedCache.SetAsync("expires", "https://example.com");

            await Task.Delay(TimeSpan.FromMilliseconds(1500));

            Assert.False(await Database.KeyExistsAsync("url:expires"));
        }

        [Fact]
        public async Task Remove_ExistingKey_DeletesKey()
        {
            await _cache.SetAsync("remove", "https://example.com");

            bool removed = await _cache.RemoveAsync("remove");

            Assert.True(removed);
            Assert.Equal(UrlCacheStatus.Miss, (await _cache.GetAsync("remove")).Status);
        }

        [Fact]
        public async Task SetNotFound_ThenGet_ReturnsNotFoundWithShortTimeToLive()
        {
            await _cache.SetNotFoundAsync("missing");

            UrlCacheLookup lookup = await _cache.GetAsync("missing");

            Assert.Equal(UrlCacheStatus.NotFound, lookup.Status);
            Assert.Null(lookup.OriginalUrl);

            // Reading the mark must not renew it to 1 hour.
            TimeSpan? timeToLive = await Database.KeyTimeToLiveAsync("url:missing");
            Assert.NotNull(timeToLive);
            Assert.InRange(timeToLive.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task Set_AfterNotFound_ReplacesMark()
        {
            await _cache.SetNotFoundAsync("created-later");

            await _cache.SetAsync("created-later", "https://example.com/new");

            UrlCacheLookup lookup = await _cache.GetAsync("created-later");
            Assert.Equal(UrlCacheStatus.Found, lookup.Status);
            Assert.Equal("https://example.com/new", lookup.OriginalUrl);
        }

        [Fact]
        public async Task AllOperations_RedisDown_DoNotThrowAndGetReturnsUnavailable()
        {
            ConfigurationOptions down = ConfigurationOptions.Parse("127.0.0.1:1,abortConnect=false,connectTimeout=500");

            using (ConnectionMultiplexer connection = await ConnectionMultiplexer.ConnectAsync(down))
            {
                RedisUrlCache cache = CreateCache(connection, OneHour);

                Assert.Equal(UrlCacheStatus.Unavailable, (await cache.GetAsync("any")).Status);
                await cache.SetAsync("any", "https://example.com");
                await cache.SetNotFoundAsync("any");

                // Remove is the only one that says it failed: deleting a link depends on it (T29).
                Assert.False(await cache.RemoveAsync("any"));
            }
        }

        private IDatabase Database
        {
            get { return _fixture.Connection.GetDatabase(); }
        }

        public static RedisUrlCache CreateCache(IConnectionMultiplexer connection, TimeSpan timeToLive)
        {
            UrlCacheOptions options = new UrlCacheOptions
            {
                TimeToLive = timeToLive,
                NotFoundTimeToLive = TimeSpan.FromMinutes(1),
                OperationTimeout = TimeSpan.FromMilliseconds(500)
            };

            return new RedisUrlCache(connection, options, NullLogger<RedisUrlCache>.Instance);
        }
    }
}