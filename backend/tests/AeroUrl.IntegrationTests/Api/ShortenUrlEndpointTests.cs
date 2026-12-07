using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using StackExchange.Redis;

namespace AeroUrl.IntegrationTests.Api
{
    public class ShortenUrlEndpointTests : IClassFixture<ApiFactory>
    {
        private const string Route = "/api/shorten";

        private readonly ApiFactory _factory;

        private readonly HttpClient _client;

        public ShortenUrlEndpointTests(ApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Post_ValidUrl_Returns201AndSavesLink()
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync(Route, new { url = "https://example.com/page" });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            JsonElement body = await ReadJsonAsync(response);
            string shortCode = body.GetProperty("shortCode").GetString()!;
            string shortUrl = body.GetProperty("shortUrl").GetString()!;

            Assert.True(shortCode.Length >= 6);
            Assert.Equal(ApiFactory.PublicBaseUrl + shortCode, shortUrl);
            Assert.Equal(shortUrl, response.Headers.Location!.AbsoluteUri);
            Assert.Equal("https://example.com/page", body.GetProperty("originalUrl").GetString());

            // The internal id must never leave the Api.
            Assert.False(body.TryGetProperty("id", out _));

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                AeroUrlDbContext context = scope.ServiceProvider.GetRequiredService<AeroUrlDbContext>();
                ShortUrl? saved = await context.ShortUrls.SingleOrDefaultAsync(link => link.ShortCode == shortCode);

                Assert.NotNull(saved);
                Assert.Equal("https://example.com/page", saved.OriginalUrl);
            }
        }

        [Theory]
        [InlineData("", "Empty")]
        [InlineData("not a url", "NotAbsolute")]
        [InlineData("ftp://example.com/file", "UnsupportedScheme")]
        [InlineData("https://user:secret@example.com", "HasCredentials")]
        [InlineData("http://localhost/admin", "LocalAddress")]
        [InlineData("http://169.254.169.254/latest", "LocalAddress")]
        [InlineData("https://aero.test/abc123", "OwnDomain")]
        public async Task Post_InvalidUrl_Returns400ProblemWithoutEchoingUrl(string url, string errorCode)
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync(Route, new { url });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);

            string text = await response.Content.ReadAsStringAsync();
            JsonElement body = JsonDocument.Parse(text).RootElement;

            Assert.Equal(errorCode, body.GetProperty("errorCode").GetString());

            if (url.Length > 0)
            {
                Assert.DoesNotContain(url, text);
            }
        }

        [Fact]
        public async Task Post_UrlOverMaxLength_Returns400TooLong()
        {
            string url = "https://example.com/" + new string('a', 4_100);

            HttpResponseMessage response = await _client.PostAsJsonAsync(Route, new { url });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("TooLong", (await ReadJsonAsync(response)).GetProperty("errorCode").GetString());
        }

        [Fact]
        public async Task Post_WithoutUrlField_Returns400Empty()
        {
            HttpResponseMessage response = await PostRawAsync("{}", "application/json");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("Empty", (await ReadJsonAsync(response)).GetProperty("errorCode").GetString());
        }

        [Theory]
        [InlineData("{\"url\":")]
        [InlineData("")]
        [InlineData("[1, 2, 3]")]
        public async Task Post_MalformedOrEmptyBody_Returns400Problem(string json)
        {
            HttpResponseMessage response = await PostRawAsync(json, "application/json");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        }

        [Fact]
        public async Task Post_NotJson_Returns415()
        {
            HttpResponseMessage response = await PostRawAsync("https://example.com", "text/plain");

            Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        }

        [Fact]
        public async Task Post_BodyOverLimit_Returns413()
        {
            string json = "{\"url\":\"https://example.com/" + new string('a', 40 * 1024) + "\"}";

            HttpResponseMessage response = await PostRawAsync(json, "application/json");

            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        }

        [Fact]
        public async Task Post_ExtraFields_AreIgnored()
        {
            string json = "{\"url\":\"https://example.com/extra\",\"id\":999999,\"shortCode\":\"hacked\"}";

            HttpResponseMessage response = await PostRawAsync(json, "application/json");

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.NotEqual("hacked", (await ReadJsonAsync(response)).GetProperty("shortCode").GetString());
        }

        [Fact]
        public async Task Post_CounterDeletedFromRedis_StillCreatesWithoutRepeatingCode()
        {
            HttpResponseMessage first = await _client.PostAsJsonAsync(Route, new { url = "https://example.com/first" });
            string firstCode = (await ReadJsonAsync(first)).GetProperty("shortCode").GetString()!;

            // Simulates Redis losing the counter: the next INCR would start again from 1.
            IConnectionMultiplexer redis = _factory.Services.GetRequiredService<IConnectionMultiplexer>();
            await redis.GetDatabase().KeyDeleteAsync("next_id");

            HttpResponseMessage second = await _client.PostAsJsonAsync(Route, new { url = "https://example.com/second" });

            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            Assert.NotEqual(firstCode, (await ReadJsonAsync(second)).GetProperty("shortCode").GetString());
        }

        [Fact]
        public async Task Post_Response_HasSecurityHeadersAndNoServerHeader()
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync(Route, new { url = "https://example.com/headers" });

            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.False(response.Headers.Contains("Server"));
        }

        private async Task<HttpResponseMessage> PostRawAsync(string content, string mediaType)
        {
            StringContent body = new StringContent(content, Encoding.UTF8, mediaType);

            return await _client.PostAsync(Route, body);
        }

        private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
        {
            string text = await response.Content.ReadAsStringAsync();

            return JsonDocument.Parse(text).RootElement;
        }
    }
}