using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Api.Security;

using Microsoft.AspNetCore.Mvc.Testing;

namespace AeroUrl.IntegrationTests.Api
{
    // Requests that change data with a session need "X-Requested-With: XMLHttpRequest" (T35).
    public class CsrfHeaderTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public CsrfHeaderTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task LoggedIn_ShortenWithoutHeader_Returns403AndCreatesNothing()
        {
            HttpClient user = await SignInAsync("9001", "Ana");

            HttpResponseMessage response = await user.PostAsJsonAsync("/api/shorten", new { url = "https://example.com/csrf" });

            await AssertForbiddenAsync(response);

            using (JsonDocument json = JsonDocument.Parse(await user.GetStringAsync("/api/urls")))
            {
                Assert.Equal(0, json.RootElement.GetProperty("items").GetArrayLength());
            }
        }

        [Fact]
        public async Task LoggedIn_DeleteWithoutHeader_Returns403AndKeepsTheLink()
        {
            HttpClient user = await SignInAsync("9002", "Bruno");
            string code = await ShortenAsync(user, "https://example.com/keep", withHeader: true);

            HttpResponseMessage response = await user.DeleteAsync("/api/urls/" + code);

            await AssertForbiddenAsync(response);
            Assert.Equal(HttpStatusCode.TemporaryRedirect, (await CreateClient().GetAsync("/" + code)).StatusCode);
        }

        [Fact]
        public async Task LoggedIn_LogoutWithoutHeader_Returns403AndKeepsTheSession()
        {
            HttpClient user = await SignInAsync("9003", "Carla");

            HttpResponseMessage response = await user.PostAsync("/api/auth/logout", null);

            await AssertForbiddenAsync(response);
            Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/auth/me")).StatusCode);
        }

        [Fact]
        public async Task LoggedIn_WithHeader_Works()
        {
            HttpClient user = await SignInAsync("9004", "Davi");

            string code = await ShortenAsync(user, "https://example.com/with-header", withHeader: true);

            HttpRequestMessage delete = new HttpRequestMessage(HttpMethod.Delete, "/api/urls/" + code);
            delete.Headers.Add(CsrfHeaderExtensions.HeaderName, CsrfHeaderExtensions.HeaderValue);

            Assert.Equal(HttpStatusCode.NoContent, (await user.SendAsync(delete)).StatusCode);
        }

        [Fact]
        public async Task LoggedIn_WrongHeaderValue_Returns403()
        {
            HttpClient user = await SignInAsync("9005", "Eva");
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url = "https://example.com/wrong" })
            };
            request.Headers.Add(CsrfHeaderExtensions.HeaderName, "1");

            await AssertForbiddenAsync(await user.SendAsync(request));
        }

        [Fact]
        public async Task LoggedIn_ReadsNeedNoHeader()
        {
            HttpClient user = await SignInAsync("9006", "Fabio");

            Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/urls")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/auth/me")).StatusCode);
        }

        [Fact]
        public async Task Anonymous_ShortenWithoutHeader_StillWorks()
        {
            // Without a session there is nothing to borrow: curl and scripts keep working.
            HttpResponseMessage response = await CreateClient().PostAsJsonAsync("/api/shorten", new { url = "https://example.com/anon-csrf" });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        private static async Task AssertForbiddenAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                Assert.Equal("Forbidden", json.RootElement.GetProperty("title").GetString());
                Assert.Equal("This request is missing a required header.", json.RootElement.GetProperty("detail").GetString());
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

        // Signed in WITHOUT the header on the client, so each test chooses when to send it.
        private async Task<HttpClient> SignInAsync(string providerUserId, string name)
        {
            HttpClient client = CreateClient();
            HttpResponseMessage response = await client.PostAsync(
                $"{TestSignInStartupFilter.Path}?provider=github&id={providerUserId}&name={Uri.EscapeDataString(name)}",
                null);
            response.EnsureSuccessStatusCode();

            return client;
        }

        private static async Task<string> ShortenAsync(HttpClient client, string url, bool withHeader)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/shorten")
            {
                Content = JsonContent.Create(new { url })
            };

            if (withHeader)
            {
                request.Headers.Add(CsrfHeaderExtensions.HeaderName, CsrfHeaderExtensions.HeaderValue);
            }

            HttpResponseMessage response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                return json.RootElement.GetProperty("shortCode").GetString()!;
            }
        }
    }
}