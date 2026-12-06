using System.Net;
using System.Net.Http.Json;

namespace AeroUrl.IntegrationTests.Api
{
    // Without ForwardedHeaders:KnownNetworks (for example "dotnet run" on the developer machine) nobody is trusted.
    public class ForwardedHeadersDisabledTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public ForwardedHeadersDisabledTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task WithoutTrustedNetworks_ForwardedForIsIgnoredEvenFromPrivateAddresses()
        {
            HttpClient client = _factory.CreateClient();

            for (int i = 0; i < 10; i++)
            {
                Assert.Equal(HttpStatusCode.Created, await ShortenAsync(client, $"203.0.113.{i + 1}"));
            }

            HttpStatusCode response = await ShortenAsync(client, "203.0.113.50");

            Assert.Equal(HttpStatusCode.TooManyRequests, response);
        }

        private static async Task<HttpStatusCode> ShortenAsync(HttpClient client, string forwardedFor)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url = "https://example.com/not-trusted" })
            };

            request.Headers.Add(TestClientIpStartupFilter.HeaderName, "10.20.0.5");
            request.Headers.Add("X-Forwarded-For", forwardedFor);

            HttpResponseMessage response = await client.SendAsync(request);

            return response.StatusCode;
        }
    }
}