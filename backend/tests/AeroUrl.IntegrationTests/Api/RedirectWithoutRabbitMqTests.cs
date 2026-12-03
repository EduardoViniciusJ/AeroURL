using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace AeroUrl.IntegrationTests.Api
{
    public class RedirectWithoutRabbitMqTests : IClassFixture<RabbitMqDownApiFactory>
    {
        private readonly HttpClient _client;

        public RedirectWithoutRabbitMqTests(RabbitMqDownApiFactory factory)
        {
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        [Fact]
        public async Task Get_RabbitMqDown_StillRedirectsWithoutWaiting()
        {
            HttpResponseMessage created = await _client.PostAsJsonAsync("/api/shorten", new { url = "https://example.com/no-rabbit" });
            created.EnsureSuccessStatusCode();

            string shortCode;

            using (JsonDocument json = JsonDocument.Parse(await created.Content.ReadAsStringAsync()))
            {
                shortCode = json.RootElement.GetProperty("shortCode").GetString()!;
            }

            for (int i = 0; i < 5; i++)
            {
                Stopwatch stopwatch = Stopwatch.StartNew();
                HttpResponseMessage response = await _client.GetAsync("/" + shortCode);
                stopwatch.Stop();

                Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
                Assert.True(stopwatch.Elapsed < TimeSpan.FromMilliseconds(500), $"Redirect took {stopwatch.Elapsed}.");
            }
        }
    }
}