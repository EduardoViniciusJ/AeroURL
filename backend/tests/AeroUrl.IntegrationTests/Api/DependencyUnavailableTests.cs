using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AeroUrl.IntegrationTests.Api
{
    public class DependencyUnavailableTests : IClassFixture<UnavailableApiFactory>
    {
        private readonly HttpClient _client;

        public DependencyUnavailableTests(UnavailableApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Post_DatabaseAndCacheDown_Returns503WithGenericProblem()
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync("/api/shorten", new { url = "https://example.com/page" });

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);

            string text = await response.Content.ReadAsStringAsync();
            JsonElement body = JsonDocument.Parse(text).RootElement;

            Assert.Equal("Service unavailable", body.GetProperty("title").GetString());

            // No internal detail: no exception, host, port or stack trace.
            Assert.DoesNotContain("Exception", text);
            Assert.DoesNotContain("127.0.0.1", text);
            Assert.DoesNotContain("   at ", text);
        }
    }
}