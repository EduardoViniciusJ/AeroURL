using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Infrastructure.Messaging;
using AeroUrl.IntegrationTests.Messaging;

using Microsoft.AspNetCore.Mvc.Testing;

using RabbitMQ.Client;

namespace AeroUrl.IntegrationTests.Api
{
    // The real Api publishes one message per redirect, through the in-memory queue and the background publisher.
    public class ClickEventsTests : IClassFixture<ApiFactory>
    {
        private static readonly TimeSpan WaitForMessages = TimeSpan.FromSeconds(10);

        private readonly ApiFactory _factory;

        private readonly HttpClient _client;

        public ClickEventsTests(ApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        [Fact]
        public async Task Redirects_EachOnePublishesOneMessage()
        {
            string shortCode = await CreateLinkAsync("https://example.com/clicks");

            for (int i = 0; i < 3; i++)
            {
                HttpResponseMessage response = await _client.GetAsync("/" + shortCode);
                Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            }

            List<ClickEvent> events = await TakeEventsAsync(expected: 3);

            Assert.Equal(3, events.Count);
            Assert.All(events, clickEvent => Assert.Equal(shortCode, clickEvent.ShortCode));
            Assert.Equal(3, events.Select(clickEvent => clickEvent.EventId).Distinct().Count());
        }

        [Fact]
        public async Task NotFoundAndMalformedCodes_PublishNothing()
        {
            // Drains anything left by other tests of this class.
            await TakeEventsAsync(expected: 0);

            await _client.GetAsync("/" + "zzzzzzzz");
            await _client.GetAsync("/favicon.ico");

            List<ClickEvent> events = await TakeEventsAsync(expected: 1, timeout: TimeSpan.FromSeconds(2));

            Assert.Empty(events);
        }

        private async Task<List<ClickEvent>> TakeEventsAsync(int expected, TimeSpan? timeout = null)
        {
            List<BasicGetResult> messages = await RabbitMqTestReader.TakeAsync(
                _factory.RabbitMqConnectionString,
                ClickEventTopology.Queue,
                expected,
                timeout ?? WaitForMessages);

            List<ClickEvent> events = new List<ClickEvent>();

            foreach (BasicGetResult message in messages)
            {
                Assert.True(ClickEventSerializer.TryDeserialize(message.Body.Span, out ClickEvent? clickEvent));
                events.Add(clickEvent!);
            }

            return events;
        }

        private async Task<string> CreateLinkAsync(string url)
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync("/api/shorten", new { url });
            response.EnsureSuccessStatusCode();

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                return json.RootElement.GetProperty("shortCode").GetString()!;
            }
        }
    }
}