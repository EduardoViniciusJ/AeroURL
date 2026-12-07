using System.Net;

namespace AeroUrl.IntegrationTests.Api
{
    public class HealthEndpointsTests : IClassFixture<ApiFactory>
    {
        private readonly HttpClient _client;

        public HealthEndpointsTests(ApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Theory]
        [InlineData("/health/live")]
        [InlineData("/health/ready")]
        public async Task Health_AllServicesUp_Returns200HealthyWithoutCaching(string path)
        {
            HttpResponseMessage response = await _client.GetAsync(path);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
            Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        }
    }
}