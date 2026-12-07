using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Api.Security;

using Microsoft.AspNetCore.Mvc.Testing;

namespace AeroUrl.IntegrationTests.Api
{
    // Behind Vercel (T42): the server answers only Vercel, the login returns to the Vercel domain
    // and the rate limit counts the visitor, not Vercel.
    public class EdgeProxyTests : IClassFixture<EdgeProxyApiFactory>
    {
        // RateLimit:PermitLimit in appsettings.json.
        private const int PermitLimit = 10;

        // Every request through Vercel arrives from the same few addresses.
        private const string VercelIp = "198.51.100.40";

        private readonly EdgeProxyApiFactory _factory;

        public EdgeProxyTests(EdgeProxyApiFactory factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData(null)]
        [InlineData("wrong-secret-with-at-least-32-characters!!")]
        [InlineData("test-edge-secret-with-at-least-32-characterS")]
        public async Task WithoutTheRightSecret_EveryAddressIs404(string? secret)
        {
            foreach (string path in new[] { "/api/auth/me", "/api/urls", "/abcdef", "/health/ready", "/signin-github" })
            {
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
                AddSecret(request, secret);

                HttpResponseMessage response = await CreateClient().SendAsync(request);

                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            }
        }

        [Fact]
        public async Task WithoutTheSecret_ShortenIs404AndCreatesNothing()
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url = "https://example.com/direct" })
            };

            HttpResponseMessage response = await CreateClient().SendAsync(request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Liveness_WorksWithoutTheSecret()
        {
            HttpResponseMessage response = await CreateClient().GetAsync("/health/live");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task WithTheSecret_ShortenAndRedirectWork()
        {
            HttpRequestMessage shorten = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url = "https://example.com/through-vercel" })
            };
            AddSecret(shorten, EdgeProxyApiFactory.Secret);

            HttpResponseMessage created = await CreateClient().SendAsync(shorten);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);

            string code;
            using (JsonDocument json = JsonDocument.Parse(await created.Content.ReadAsStringAsync()))
            {
                code = json.RootElement.GetProperty("shortCode").GetString()!;
            }

            HttpRequestMessage redirect = new HttpRequestMessage(HttpMethod.Get, "/" + code);
            AddSecret(redirect, EdgeProxyApiFactory.Secret);

            HttpResponseMessage response = await CreateClient().SendAsync(redirect);

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            Assert.Equal("https://example.com/through-vercel", response.Headers.Location?.OriginalString);
        }

        [Fact]
        public async Task WithTheSecret_LoginReturnsToThePublicDomain()
        {
            // The server is reached by its own name over plain HTTP; the browser is on the public domain.
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login/github");
            AddSecret(request, EdgeProxyApiFactory.Secret);

            HttpResponseMessage response = await CreateClient("http://server.internal").SendAsync(request);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains(
                "redirect_uri=" + Uri.EscapeDataString(ApiFactory.PublicBaseUrl + "signin-github"),
                response.Headers.Location!.Query);
        }

        [Fact]
        public async Task WithTheSecret_RateLimitCountsTheVisitorNotVercel()
        {
            for (int i = 0; i < PermitLimit; i++)
            {
                Assert.Equal(HttpStatusCode.Created, await ShortenThroughVercelAsync("203.0.113.50"));
            }

            Assert.Equal(HttpStatusCode.TooManyRequests, await ShortenThroughVercelAsync("203.0.113.50"));
            Assert.Equal(HttpStatusCode.Created, await ShortenThroughVercelAsync("203.0.113.51"));
        }

        [Fact]
        public async Task WithTheSecret_InvalidVisitorIp_FallsBackToTheConnection()
        {
            // Everyone without a readable IP shares the connection's limit: it fails closed, not open.
            for (int i = 0; i < PermitLimit; i++)
            {
                Assert.Equal(HttpStatusCode.Created, await ShortenThroughVercelAsync("not-an-ip", "198.51.100.77"));
            }

            Assert.Equal(HttpStatusCode.TooManyRequests, await ShortenThroughVercelAsync("also-not-an-ip", "198.51.100.77"));
        }

        private async Task<HttpStatusCode> ShortenThroughVercelAsync(string visitorIp, string connectingIp = VercelIp)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url = "https://example.com/visitor" })
            };
            AddSecret(request, EdgeProxyApiFactory.Secret);
            request.Headers.Add(TestClientIpStartupFilter.HeaderName, connectingIp);
            request.Headers.TryAddWithoutValidation(EdgeProxyApiFactory.ClientIpHeader, visitorIp + ", " + connectingIp);

            HttpResponseMessage response = await CreateClient().SendAsync(request);

            return response.StatusCode;
        }

        private static void AddSecret(HttpRequestMessage request, string? secret)
        {
            if (secret is not null)
            {
                request.Headers.Add(EdgeProxyExtensions.SecretHeaderName, secret);
            }
        }

        private HttpClient CreateClient(string baseAddress = "https://localhost")
        {
            return _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri(baseAddress),
                AllowAutoRedirect = false
            });
        }
    }
}