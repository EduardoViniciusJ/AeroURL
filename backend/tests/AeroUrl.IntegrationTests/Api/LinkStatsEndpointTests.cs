using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Api.Security;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace AeroUrl.IntegrationTests.Api
{
    public class LinkStatsEndpointTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public LinkStatsEndpointTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Stats_WithoutSession_Returns401WithoutRedirect()
        {
            string code = await ShortenAsync(await SignInAsync("5001", "Ana"), "https://example.com/no-session");

            HttpResponseMessage response = await CreateClient().GetAsync(StatsPath(code));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Null(response.Headers.Location);
        }

        [Fact]
        public async Task Stats_Owner_SeesClicksLastClickAndCreationWithoutInternalId()
        {
            HttpClient owner = await SignInAsync("5002", "Bruno");
            string code = await ShortenAsync(owner, "https://example.com/owner");
            DateTimeOffset lastClick = new DateTimeOffset(2026, 12, 6, 10, 30, 0, TimeSpan.Zero);
            await SetClicksAsync(code, 42, lastClick);

            HttpResponseMessage response = await owner.GetAsync(StatsPath(code));
            string text = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

            using (JsonDocument json = JsonDocument.Parse(text))
            {
                JsonElement body = json.RootElement;

                Assert.Equal(code, body.GetProperty("shortCode").GetString());
                Assert.Equal(42, body.GetProperty("clickCount").GetInt64());
                Assert.Equal(lastClick, body.GetProperty("lastClickedAt").GetDateTimeOffset());
                Assert.True(body.TryGetProperty("createdAt", out _));

                // Only the four expected fields: no id, owner or original URL.
                Assert.Equal(4, body.EnumerateObject().Count());
            }

            Assert.DoesNotContain("example.com", text);
        }

        [Fact]
        public async Task Stats_LinkWithoutClicks_ReturnsZeroAndNullLastClick()
        {
            HttpClient owner = await SignInAsync("5003", "Carla");
            string code = await ShortenAsync(owner, "https://example.com/no-clicks");

            HttpResponseMessage response = await owner.GetAsync(StatsPath(code));

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                Assert.Equal(0, json.RootElement.GetProperty("clickCount").GetInt64());
                Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("lastClickedAt").ValueKind);
            }
        }

        [Fact]
        public async Task Stats_OtherUsersLink_Returns404SameAsUnknownCode()
        {
            string code = await ShortenAsync(await SignInAsync("5004", "Davi"), "https://example.com/davi");
            string unknownCode = await UnknownWellFormedCodeAsync();
            HttpClient intruder = await SignInAsync("5005", "Eva");

            HttpResponseMessage otherUsers = await intruder.GetAsync(StatsPath(code));
            HttpResponseMessage unknown = await intruder.GetAsync(StatsPath(unknownCode));

            Assert.Equal(HttpStatusCode.NotFound, otherUsers.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

            // Same answer (only the traceId changes): nothing tells the intruder that the first code exists.
            Assert.Equal(await ProblemTextAsync(unknown), await ProblemTextAsync(otherUsers));
        }

        [Fact]
        public async Task Stats_AnonymousLink_Returns404()
        {
            string code = await ShortenAsync(CreateClient(), "https://example.com/anonymous");
            HttpClient user = await SignInAsync("5006", "Fabio");

            HttpResponseMessage response = await user.GetAsync(StatsPath(code));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Theory]
        [InlineData("not-a-code!")]
        [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public async Task Stats_MalformedCode_Returns404WithoutEchoingIt(string code)
        {
            HttpClient user = await SignInAsync("5007", "Gabi");

            HttpResponseMessage response = await user.GetAsync(StatsPath(code));
            string text = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain(code, text);
        }

        [Fact]
        public async Task Stats_DoesNotCountAsClick()
        {
            HttpClient owner = await SignInAsync("5008", "Hugo");
            string code = await ShortenAsync(owner, "https://example.com/not-a-click");

            await owner.GetAsync(StatsPath(code));
            HttpResponseMessage response = await owner.GetAsync(StatsPath(code));

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                Assert.Equal(0, json.RootElement.GetProperty("clickCount").GetInt64());
            }
        }

        // HTTPS: the session cookie is Secure and only travels over HTTPS.
        private HttpClient CreateClient()
        {
            return _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
        }

        private async Task<HttpClient> SignInAsync(string providerUserId, string name)
        {
            HttpClient client = CreateClient();
            HttpResponseMessage response = await client.PostAsync(
                $"{TestSignInStartupFilter.Path}?provider=github&id={providerUserId}&name={Uri.EscapeDataString(name)}",
                null);
            response.EnsureSuccessStatusCode();

            // What the frontend sends on every call: changes with a session need it (T35).
            client.DefaultRequestHeaders.Add(CsrfHeaderExtensions.HeaderName, CsrfHeaderExtensions.HeaderValue);

            return client;
        }

        // Status, title and detail of a Problem Details answer; the per-request traceId is left out.
        private static async Task<string> ProblemTextAsync(HttpResponseMessage response)
        {
            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                JsonElement body = json.RootElement;

                return $"{body.GetProperty("status").GetInt32()}|{body.GetProperty("title").GetString()}|{body.GetProperty("detail").GetString()}";
            }
        }

        private static string StatsPath(string shortCode)
        {
            return $"/api/urls/{Uri.EscapeDataString(shortCode)}/stats";
        }

        private static async Task<string> ShortenAsync(HttpClient client, string url)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/shorten", new { url });
            response.EnsureSuccessStatusCode();

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                return json.RootElement.GetProperty("shortCode").GetString()!;
            }
        }

        // A real, well-formed code whose link was removed: it passes the format check and reaches the database.
        private async Task<string> UnknownWellFormedCodeAsync()
        {
            string code = await ShortenAsync(CreateClient(), "https://example.com/removed");

            using (AeroUrlDbContext context = CreateContext())
            {
                await context.ShortUrls.Where(shortUrl => shortUrl.ShortCode == code).ExecuteDeleteAsync();
            }

            return code;
        }

        // The Worker is not running in these tests: the numbers are written as it would write them.
        private async Task SetClicksAsync(string shortCode, long clickCount, DateTimeOffset lastClickedAt)
        {
            using (AeroUrlDbContext context = CreateContext())
            {
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE short_urls SET click_count = {clickCount}, last_clicked_at = {lastClickedAt} WHERE short_code = {shortCode}");
            }
        }

        private AeroUrlDbContext CreateContext()
        {
            DbContextOptions<AeroUrlDbContext> options = new DbContextOptionsBuilder<AeroUrlDbContext>()
                .UseNpgsql(_factory.PostgresConnectionString)
                .Options;

            return new AeroUrlDbContext(options);
        }
    }
}