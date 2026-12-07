using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Api.Security;

using Microsoft.AspNetCore.Mvc.Testing;

namespace AeroUrl.IntegrationTests.Api
{
    public class MyLinksEndpointsTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public MyLinksEndpointsTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ListAndDelete_WithoutSession_Return401()
        {
            string code = await ShortenAsync(await SignInAsync("6001", "Ana"), "https://example.com/no-session");
            HttpClient anonymous = CreateClient();

            HttpResponseMessage list = await anonymous.GetAsync("/api/urls");
            HttpResponseMessage delete = await anonymous.DeleteAsync(DeletePath(code));

            Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
            Assert.Equal(HttpStatusCode.TemporaryRedirect, (await anonymous.GetAsync("/" + code)).StatusCode);
        }

        [Fact]
        public async Task List_ShowsOnlyMyLinksNewestFirstWithoutInternalId()
        {
            HttpClient owner = await SignInAsync("6002", "Bruno");
            string first = await ShortenAsync(owner, "https://example.com/first");
            string second = await ShortenAsync(owner, "https://example.com/second");
            await ShortenAsync(await SignInAsync("6003", "Carla"), "https://example.com/carla");
            await ShortenAsync(CreateClient(), "https://example.com/anonymous");

            HttpResponseMessage response = await owner.GetAsync("/api/urls");
            string text = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

            using (JsonDocument json = JsonDocument.Parse(text))
            {
                JsonElement[] items = json.RootElement.GetProperty("items").EnumerateArray().ToArray();

                Assert.Equal(new[] { second, first }, items.Select(item => item.GetProperty("shortCode").GetString()));
                Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("nextCursor").ValueKind);

                JsonElement newest = items[0];
                Assert.Equal(ApiFactory.PublicBaseUrl + second, newest.GetProperty("shortUrl").GetString());
                Assert.Equal("https://example.com/second", newest.GetProperty("originalUrl").GetString());
                Assert.Equal(0, newest.GetProperty("clickCount").GetInt64());

                // Only the six expected fields: no id and no owner.
                Assert.Equal(
                    new[] { "shortCode", "shortUrl", "originalUrl", "clickCount", "lastClickedAt", "createdAt" },
                    newest.EnumerateObject().Select(property => property.Name));
            }

            Assert.DoesNotContain("carla", text);
            Assert.DoesNotContain("anonymous", text);
        }

        [Fact]
        public async Task List_FollowsTheCursorPageByPage()
        {
            HttpClient owner = await SignInAsync("6004", "Davi");
            List<string> created = new List<string>();

            for (int i = 0; i < 5; i++)
            {
                created.Add(await ShortenAsync(owner, $"https://example.com/page/{i}"));
            }

            List<string> seen = new List<string>();
            string? cursor = null;
            int pages = 0;

            do
            {
                string path = cursor is null ? "/api/urls?limit=2" : $"/api/urls?limit=2&after={Uri.EscapeDataString(cursor)}";

                using (JsonDocument json = JsonDocument.Parse(await owner.GetStringAsync(path)))
                {
                    seen.AddRange(json.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("shortCode").GetString()!));
                    cursor = json.RootElement.GetProperty("nextCursor").GetString();
                }

                pages++;
            }
            while (cursor is not null);

            created.Reverse();
            Assert.Equal(created, seen);
            Assert.Equal(3, pages);
        }

        [Theory]
        [InlineData("limit=0")]
        [InlineData("limit=51")]
        [InlineData("limit=-1")]
        [InlineData("limit=abc")]
        [InlineData("after=not-a-code!")]
        [InlineData("after=")]
        public async Task List_BadPageParameters_Return400WithFixedText(string query)
        {
            HttpClient user = await SignInAsync("6005", "Eva");

            HttpResponseMessage response = await user.GetAsync("/api/urls?" + query);
            string text = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            // Fixed title and detail, whatever was sent (the random traceId is not compared).
            using (JsonDocument json = JsonDocument.Parse(text))
            {
                Assert.Equal("Invalid page", json.RootElement.GetProperty("title").GetString());
                Assert.Equal(
                    "Use a cursor returned by this endpoint and a limit from 1 to 50.",
                    json.RootElement.GetProperty("detail").GetString());
            }
        }

        [Fact]
        public async Task Delete_Owner_Returns204AndTheLinkStopsRedirectingEvenWhenCached()
        {
            HttpClient owner = await SignInAsync("6006", "Fabio");
            string code = await ShortenAsync(owner, "https://example.com/to-delete");
            HttpClient visitor = CreateClient();

            // The first visit puts the URL in Redis.
            Assert.Equal(HttpStatusCode.TemporaryRedirect, (await visitor.GetAsync("/" + code)).StatusCode);

            HttpResponseMessage delete = await owner.DeleteAsync(DeletePath(code));

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/" + code)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/urls/{code}/stats")).StatusCode);
            Assert.DoesNotContain(code, await owner.GetStringAsync("/api/urls"));
        }

        [Fact]
        public async Task Delete_Twice_SecondIs404()
        {
            HttpClient owner = await SignInAsync("6007", "Gabi");
            string code = await ShortenAsync(owner, "https://example.com/twice");

            await owner.DeleteAsync(DeletePath(code));
            HttpResponseMessage second = await owner.DeleteAsync(DeletePath(code));

            Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        }

        [Fact]
        public async Task Delete_OtherUsersOrAnonymousLink_Same404AndTheLinkKeepsWorking()
        {
            string othersCode = await ShortenAsync(await SignInAsync("6008", "Hugo"), "https://example.com/hugo");
            string anonymousCode = await ShortenAsync(CreateClient(), "https://example.com/anonymous-delete");
            HttpClient intruder = await SignInAsync("6009", "Iris");

            HttpResponseMessage others = await intruder.DeleteAsync(DeletePath(othersCode));
            HttpResponseMessage anonymous = await intruder.DeleteAsync(DeletePath(anonymousCode));

            Assert.Equal(HttpStatusCode.NotFound, others.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, anonymous.StatusCode);
            Assert.Equal(await ProblemTextAsync(anonymous), await ProblemTextAsync(others));
            Assert.Equal(HttpStatusCode.TemporaryRedirect, (await CreateClient().GetAsync("/" + othersCode)).StatusCode);
            Assert.Equal(HttpStatusCode.TemporaryRedirect, (await CreateClient().GetAsync("/" + anonymousCode)).StatusCode);
        }

        [Theory]
        [InlineData("not-a-code!")]
        [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public async Task Delete_MalformedCode_Returns404WithoutEchoingIt(string code)
        {
            HttpClient user = await SignInAsync("6010", "Joao");

            HttpResponseMessage response = await user.DeleteAsync(DeletePath(code));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain(code, await response.Content.ReadAsStringAsync());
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

        private static string DeletePath(string shortCode)
        {
            return "/api/urls/" + Uri.EscapeDataString(shortCode);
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

        // Status, title and detail of a Problem Details answer; the per-request traceId is left out.
        private static async Task<string> ProblemTextAsync(HttpResponseMessage response)
        {
            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                JsonElement body = json.RootElement;

                return $"{body.GetProperty("status").GetInt32()}|{body.GetProperty("title").GetString()}|{body.GetProperty("detail").GetString()}";
            }
        }
    }
}