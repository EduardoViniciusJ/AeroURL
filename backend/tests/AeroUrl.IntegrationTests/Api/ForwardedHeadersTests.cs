using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace AeroUrl.IntegrationTests.Api
{
    // Behind Traefik (T26): the rate limit must count the real client, and nobody outside the proxy may choose that IP.
    public class ForwardedHeadersTests : IClassFixture<ForwardedHeadersApiFactory>
    {
        // RateLimit:PermitLimit in appsettings.json.
        private const int PermitLimit = 10;

        private readonly ForwardedHeadersApiFactory _factory;

        public ForwardedHeadersTests(ForwardedHeadersApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task FromTrustedProxy_RateLimitCountsTheForwardedClientIp()
        {
            HttpClient client = CreateClient("https://localhost");

            for (int i = 0; i < PermitLimit; i++)
            {
                Assert.Equal(HttpStatusCode.Created, await ShortenAsync(client, ForwardedHeadersApiFactory.ProxyIp, "203.0.113.7"));
            }

            HttpStatusCode sameClient = await ShortenAsync(client, ForwardedHeadersApiFactory.ProxyIp, "203.0.113.7");
            HttpStatusCode otherClientSameProxy = await ShortenAsync(client, ForwardedHeadersApiFactory.ProxyIp, "203.0.113.8");

            // The limit belongs to the person, not to the proxy that every request passes through.
            Assert.Equal(HttpStatusCode.TooManyRequests, sameClient);
            Assert.Equal(HttpStatusCode.Created, otherClientSameProxy);
        }

        [Fact]
        public async Task FromTrustedProxy_OnlyTheLastHopIsUsed_ValuesSentByTheClientAreIgnored()
        {
            HttpClient client = CreateClient("https://localhost");

            // The client wrote a different fake IP each time; the proxy appended the real one at the end.
            for (int i = 0; i < PermitLimit; i++)
            {
                Assert.Equal(HttpStatusCode.Created, await ShortenAsync(client, ForwardedHeadersApiFactory.ProxyIp, $"198.18.0.{i + 1}, 203.0.113.20"));
            }

            HttpStatusCode response = await ShortenAsync(client, ForwardedHeadersApiFactory.ProxyIp, "198.18.0.99, 203.0.113.20");

            Assert.Equal(HttpStatusCode.TooManyRequests, response);
        }

        [Fact]
        public async Task FromOutsideTheProxyNetwork_ForgedHeaderIsIgnored()
        {
            HttpClient client = CreateClient("https://localhost");

            // A direct caller changes X-Forwarded-For on every request to escape the limit.
            for (int i = 0; i < PermitLimit; i++)
            {
                Assert.Equal(HttpStatusCode.Created, await ShortenAsync(client, "198.51.100.9", $"203.0.113.{100 + i}"));
            }

            HttpStatusCode response = await ShortenAsync(client, "198.51.100.9", "203.0.113.200");

            Assert.Equal(HttpStatusCode.TooManyRequests, response);
        }

        [Fact]
        public async Task FromTrustedProxy_ForwardedHttps_LoginCallbackUsesHttps()
        {
            // Traefik talks plain HTTP to the Api; only the header says the browser used HTTPS.
            Uri location = await LoginLocationAsync(ForwardedHeadersApiFactory.ProxyIp);

            Assert.Contains("redirect_uri=" + Uri.EscapeDataString("https://localhost/signin-github"), location.Query);
        }

        [Fact]
        public async Task FromOutsideTheProxyNetwork_ForwardedHttpsIsIgnored()
        {
            Uri location = await LoginLocationAsync("198.51.100.10");

            Assert.Contains("redirect_uri=" + Uri.EscapeDataString("http://localhost/signin-github"), location.Query);
        }

        private async Task<Uri> LoginLocationAsync(string connectingIp)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login/github");
            request.Headers.Add(TestClientIpStartupFilter.HeaderName, connectingIp);
            request.Headers.Add("X-Forwarded-Proto", "https");

            HttpResponseMessage response = await CreateClient("http://localhost").SendAsync(request);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            return response.Headers.Location!;
        }

        private static async Task<HttpStatusCode> ShortenAsync(HttpClient client, string connectingIp, string forwardedFor)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url = "https://example.com/forwarded" })
            };

            // Who opened the connection (the proxy or a direct caller) and what the X-Forwarded-For header says.
            request.Headers.Add(TestClientIpStartupFilter.HeaderName, connectingIp);
            request.Headers.Add("X-Forwarded-For", forwardedFor);

            HttpResponseMessage response = await client.SendAsync(request);

            return response.StatusCode;
        }

        private HttpClient CreateClient(string baseAddress)
        {
            return _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri(baseAddress),
                AllowAutoRedirect = false
            });
        }
    }
}