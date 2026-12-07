using System.Net;

namespace AeroUrl.IntegrationTests.Api
{
    // PostgreSQL, Redis and RabbitMQ all down (closed ports).
    public class HealthWithServicesDownTests : IClassFixture<UnavailableApiFactory>
    {
        private readonly HttpClient _client;

        public HealthWithServicesDownTests(UnavailableApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Live_ServicesDown_StillHealthy_SoTraefikKeepsTheInstance()
        {
            // A database down hits every instance alike; removing instances would only take the whole site down.
            HttpResponseMessage response = await _client.GetAsync("/health/live");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Ready_ServicesDown_Returns503WithoutInternalDetails()
        {
            HttpResponseMessage response = await _client.GetAsync("/health/ready");
            string text = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

            // Only the word: no host, port, service name or error text.
            Assert.Equal("Unhealthy", text);
        }
    }
}