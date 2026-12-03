using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AeroUrl.IntegrationTests.Api
{
    public class ShortenRateLimitTests : IClassFixture<ApiFactory>
    {
        private const string Route = "/api/shorten";

        // T17: 10 creations per minute per IP (appsettings.json).
        private const int PermitLimit = 10;

        private readonly HttpClient _client;

        public ShortenRateLimitTests(ApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Post_OverLimit_Returns429WithRetryAfter()
        {
            string ip = "203.0.113.10";

            for (int attempt = 1; attempt <= PermitLimit; attempt++)
            {
                HttpResponseMessage allowed = await PostAsync(ip, "https://example.com/" + attempt);
                Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
            }

            HttpResponseMessage response = await PostAsync(ip, "https://example.com/over");

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);

            int retryAfter = int.Parse(response.Headers.GetValues("Retry-After").Single());
            Assert.InRange(retryAfter, 1, 60);

            string text = await response.Content.ReadAsStringAsync();
            Assert.Equal("Too many requests", JsonDocument.Parse(text).RootElement.GetProperty("title").GetString());

            // The client's IP is never sent back.
            Assert.DoesNotContain(ip, text);
        }

        [Fact]
        public async Task Post_OtherIpAfterLimit_IsStillAllowed()
        {
            for (int attempt = 0; attempt <= PermitLimit; attempt++)
            {
                await PostAsync("203.0.113.20", "https://example.com/a" + attempt);
            }

            HttpResponseMessage response = await PostAsync("203.0.113.21", "https://example.com/other");

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        [Fact]
        public async Task Post_InvalidUrls_AlsoCountTowardsLimit()
        {
            string ip = "203.0.113.30";

            for (int attempt = 1; attempt <= PermitLimit; attempt++)
            {
                HttpResponseMessage invalid = await PostAsync(ip, "not a url");
                Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            }

            HttpResponseMessage response = await PostAsync(ip, "https://example.com/valid");

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        [Fact]
        public async Task Post_IPv6SameBlock_SharesLimit()
        {
            for (int attempt = 1; attempt <= PermitLimit; attempt++)
            {
                await PostAsync("2001:db8:1:2::" + attempt.ToString("x"), "https://example.com/v6-" + attempt);
            }

            HttpResponseMessage response = await PostAsync("2001:db8:1:2::ffff", "https://example.com/v6-over");

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        private async Task<HttpResponseMessage> PostAsync(string ip, string url)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, Route)
            {
                Content = JsonContent.Create(new { url })
            };

            request.Headers.Add(TestClientIpStartupFilter.HeaderName, ip);

            return await _client.SendAsync(request);
        }
    }
}