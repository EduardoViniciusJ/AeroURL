using System.Diagnostics;
using System.Net;

using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AeroUrl.IntegrationTests.Api
{
    public class RedirectWithoutRedisTests : IClassFixture<RedisDownApiFactory>
    {
        private readonly RedisDownApiFactory _factory;

        private readonly HttpClient _client;

        public RedirectWithoutRedisTests(RedisDownApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        [Fact]
        public async Task Get_RedisDown_StillRedirectsFromDatabase()
        {
            string shortCode = _factory.Services.GetRequiredService<IShortCodeEncoder>().Encode(42);

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                AeroUrlDbContext context = scope.ServiceProvider.GetRequiredService<AeroUrlDbContext>();
                context.ShortUrls.Add(new ShortUrl(42, shortCode, "https://example.com/no-cache", DateTimeOffset.UtcNow));
                await context.SaveChangesAsync();
            }

            Stopwatch stopwatch = Stopwatch.StartNew();
            HttpResponseMessage response = await _client.GetAsync("/" + shortCode);
            stopwatch.Stop();

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            Assert.Equal("https://example.com/no-cache", response.Headers.Location!.AbsoluteUri);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromMilliseconds(1_500), $"Redirect took {stopwatch.Elapsed}.");
        }

        [Fact]
        public async Task Get_RedisDownAndUnknownCode_Returns404()
        {
            string shortCode = _factory.Services.GetRequiredService<IShortCodeEncoder>().Encode(777_777);

            HttpResponseMessage response = await _client.GetAsync("/" + shortCode);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}