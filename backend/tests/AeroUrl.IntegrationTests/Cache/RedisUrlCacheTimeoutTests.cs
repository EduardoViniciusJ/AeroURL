using System.Diagnostics;

using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Infrastructure.Cache;

using StackExchange.Redis;

namespace AeroUrl.IntegrationTests.Cache
{
    // Own class and own Redis: CLIENT PAUSE freezes the whole server.
    public class RedisUrlCacheTimeoutTests : IClassFixture<RedisFixture>
    {
        private readonly RedisFixture _fixture;

        public RedisUrlCacheTimeoutTests(RedisFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Get_RedisFrozen_GivesUpAfterTimeoutAndReturnsUnavailable()
        {
            RedisUrlCache cache = RedisUrlCacheTests.CreateCache(_fixture.Connection, TimeSpan.FromHours(1));
            await cache.SetAsync("frozen", "https://example.com");

            // CLIENT PAUSE is an admin command, so it needs its own admin connection (tests only).
            // It stays open until the end: closing it would wait for the pause to finish.
            ConnectionMultiplexer admin = await ConnectionMultiplexer.ConnectAsync(_fixture.ConnectionString + ",allowAdmin=true");

            try
            {
                // Redis stops answering commands for 3 s: connected, but slow (the dangerous case).
                await admin.GetDatabase().ExecuteAsync("CLIENT", "PAUSE", "3000", "ALL");

                Stopwatch stopwatch = Stopwatch.StartNew();
                UrlCacheLookup lookup = await cache.GetAsync("frozen");
                stopwatch.Stop();

                Assert.Equal(UrlCacheStatus.Unavailable, lookup.Status);
                Assert.InRange(stopwatch.Elapsed, TimeSpan.FromMilliseconds(400), TimeSpan.FromMilliseconds(1_500));
            }
            finally
            {
                // Lets the pause end before closing the connections.
                await Task.Delay(TimeSpan.FromSeconds(3));
                await admin.DisposeAsync();
            }
        }
    }
}