using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace AeroUrl.IntegrationTests.Api
{
    // No Api answer may be kept by a cache in between, such as Vercel's CDN in production (T42).
    public class CacheControlTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public CacheControlTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData("/api/auth/me", HttpStatusCode.Unauthorized)]
        [InlineData("/api/urls", HttpStatusCode.Unauthorized)]
        [InlineData("/zzzzzzzz", HttpStatusCode.NotFound)]
        [InlineData("/health/live", HttpStatusCode.OK)]
        public async Task EveryAnswer_IsNoStore(string path, HttpStatusCode expected)
        {
            HttpClient client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

            HttpResponseMessage response = await client.GetAsync(path);

            Assert.Equal(expected, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
        }
    }
}