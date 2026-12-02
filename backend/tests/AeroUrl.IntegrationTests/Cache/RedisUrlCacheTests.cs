using AeroUrl.Infrastructure.Cache;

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
            _cache = CreateCache(OneHour);
        }

        // Each test uses its own short code, so tests never share a key.

        [Fact]
        public async Task Get_AfterSet_ReturnsUrl()
        {
            await _cache.SetAsync("get-after-set", "https://example.com/page");

            string? url = await _cache.GetAsync("get-after-set");

            Assert.Equal("https://example.com/page", url);
        }

        [Fact]
        public async Task Get_UnknownCode_ReturnsNull()
        {
            string? url = await _cache.GetAsync("unknown-code");

            Assert.Null(url);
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
        public async Task Get_ExistingKey_RenewsTimeToLive()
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
            RedisUrlCache shortLivedCache = CreateCache(TimeSpan.FromSeconds(1));
            await shortLivedCache.SetAsync("expires", "https://example.com");

            await Task.Delay(TimeSpan.FromMilliseconds(1500));

            Assert.False(await Database.KeyExistsAsync("url:expires"));
        }

        [Fact]
        public async Task Remove_ExistingKey_DeletesKey()
        {
            await _cache.SetAsync("remove", "https://example.com");

            await _cache.RemoveAsync("remove");

            Assert.Null(await _cache.GetAsync("remove"));
        }

        private IDatabase Database
        {
            get { return _fixture.Connection.GetDatabase(); }
        }

        private RedisUrlCache CreateCache(TimeSpan timeToLive)
        {
            return new RedisUrlCache(_fixture.Connection, new UrlCacheOptions { TimeToLive = timeToLive });
        }
    }
}