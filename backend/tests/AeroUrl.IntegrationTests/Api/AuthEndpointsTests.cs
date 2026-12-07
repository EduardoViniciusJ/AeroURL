using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Api.Features.Authentication;
using AeroUrl.Api.Security;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace AeroUrl.IntegrationTests.Api
{
    public class AuthEndpointsTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public AuthEndpointsTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Me_WithoutSession_Returns401ProblemDetails()
        {
            HttpResponseMessage response = await CreateClient().GetAsync("/api/auth/me");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            // An API never sends the browser to a login page.
            Assert.Null(response.Headers.Location);
        }

        [Fact]
        public async Task Me_WithForgedCookie_Returns401()
        {
            HttpClient client = CreateClient();
            client.DefaultRequestHeaders.Add("Cookie", AuthenticationSetup.SessionCookieName + "=forged-value");

            HttpResponseMessage response = await client.GetAsync("/api/auth/me");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task SignIn_WritesHardenedSessionCookie()
        {
            HttpResponseMessage response = await CreateClient().PostAsync(SignInPath("github", "1001", "Ana"), null);

            string cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith(AuthenticationSetup.SessionCookieName + "="));
            string lower = cookie.ToLowerInvariant();

            Assert.Contains("httponly", lower);
            Assert.Contains("secure", lower);
            Assert.Contains("samesite=lax", lower);
            Assert.Contains("path=/", lower);
            Assert.Contains("expires=", lower);
            Assert.DoesNotContain("domain=", lower);
        }

        [Fact]
        public async Task Me_AfterSignIn_ReturnsNameAndProviderWithoutInternalId()
        {
            HttpClient client = CreateClient();
            await client.PostAsync(SignInPath("google", "g-2002", "Bruno"), null);

            HttpResponseMessage response = await client.GetAsync("/api/auth/me");
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using (JsonDocument json = JsonDocument.Parse(body))
            {
                Assert.Equal("Bruno", json.RootElement.GetProperty("displayName").GetString());
                Assert.Equal("google", json.RootElement.GetProperty("provider").GetString());
                Assert.Equal(2, json.RootElement.EnumerateObject().Count());
            }
        }

        [Theory]
        [InlineData("/signin-github?code=fake&state=forged")]
        [InlineData("/signin-google?error=access_denied&state=forged")]
        public async Task ProviderCallback_Fails_RedirectsHomeWithFixedFlag(string callback)
        {
            HttpResponseMessage response = await CreateClient().GetAsync(callback);

            // Back to the home page with a fixed flag: no error text from the provider, no session.
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(AuthenticationSetup.LoginFailedPath, response.Headers.Location?.OriginalString);
            Assert.DoesNotContain(response.Headers, header => header.Key == "Set-Cookie" && header.Value.Any(value => value.StartsWith(AuthenticationSetup.SessionCookieName)));
        }

        [Fact]
        public async Task Logout_EndsTheSession()
        {
            HttpClient client = CreateClient();
            await client.PostAsync(SignInPath("github", "1003", "Carla"), null);

            client.DefaultRequestHeaders.Add(CsrfHeaderExtensions.HeaderName, CsrfHeaderExtensions.HeaderValue);

            HttpResponseMessage logout = await client.PostAsync("/api/auth/logout", null);
            HttpResponseMessage me = await client.GetAsync("/api/auth/me");

            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        }

        [Fact]
        public async Task SignIn_SameAccountTwice_ReusesTheUser_AndOtherProviderIsSeparateAccount()
        {
            await CreateClient().PostAsync(SignInPath("github", "1004", "Davi"), null);
            await CreateClient().PostAsync(SignInPath("github", "1004", "Davi"), null);
            await CreateClient().PostAsync(SignInPath("google", "1004", "Davi"), null);

            using (AeroUrlDbContext context = CreateContext())
            {
                int sameGitHubAccount = await context.Users.CountAsync(user => user.Logins.Any(
                    login => login.ProviderUserId == "1004" && login.Provider == AeroUrl.Domain.Entities.LoginProvider.GitHub));
                int davis = await context.Users.CountAsync(user => user.DisplayName == "Davi");

                Assert.Equal(1, sameGitHubAccount);
                Assert.Equal(2, davis);
            }
        }

        [Fact]
        public async Task Shorten_WithSession_SavesOwner_WithoutSession_StaysAnonymous()
        {
            HttpClient loggedIn = CreateClient();
            await loggedIn.PostAsync(SignInPath("github", "1005", "Eva"), null);
            loggedIn.DefaultRequestHeaders.Add(CsrfHeaderExtensions.HeaderName, CsrfHeaderExtensions.HeaderValue);

            string ownedCode = await ShortenAsync(loggedIn, "https://example.com/owned");
            string anonymousCode = await ShortenAsync(CreateClient(), "https://example.com/anonymous");

            using (AeroUrlDbContext context = CreateContext())
            {
                long evaId = await context.Users.Where(user => user.DisplayName == "Eva").Select(user => user.Id).SingleAsync();

                Assert.Equal(evaId, await OwnerOfAsync(context, ownedCode));
                Assert.Null(await OwnerOfAsync(context, anonymousCode));
            }
        }

        [Fact]
        public async Task SessionKeys_AreStoredInPostgresEncryptedByTheCertificate()
        {
            await CreateClient().PostAsync(SignInPath("github", "1006", "Fabio"), null);

            using (AeroUrlDbContext context = CreateContext())
            {
                List<string?> keys = await context.DataProtectionKeys.Select(key => key.Xml).ToListAsync();

                Assert.NotEmpty(keys);

                // Encrypted: the XML holds only EncryptedData, never the plain <masterKey> value.
                Assert.All(keys, xml =>
                {
                    Assert.Contains("EncryptedData", xml);
                    Assert.DoesNotContain("<value>", xml);
                });
            }
        }

        [Fact]
        public async Task Login_GitHub_RedirectsToGitHubWithoutAskingForEmail()
        {
            HttpResponseMessage response = await CreateClient().GetAsync("/api/auth/login/github");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Uri location = response.Headers.Location!;
            Assert.Equal("https://github.com/login/oauth/authorize", location.GetLeftPart(UriPartial.Path));
            Assert.Contains("client_id=test-github-id", location.Query);
            Assert.Contains("redirect_uri=" + Uri.EscapeDataString("https://localhost/signin-github"), location.Query);
            Assert.DoesNotContain("email", location.Query);
        }

        [Fact]
        public async Task Login_Google_AsksOnlyForOpenIdAndProfile()
        {
            HttpResponseMessage response = await CreateClient().GetAsync("/api/auth/login/google");

            Uri location = response.Headers.Location!;
            Assert.Equal("accounts.google.com", location.Host);
            Assert.Contains("scope=openid%20profile", location.Query);
            Assert.DoesNotContain("email", location.Query);
        }

        [Theory]
        [InlineData("https://evil.example/")]
        [InlineData("//evil.example/")]
        [InlineData("/\\evil.example/")]
        [InlineData("evil.example")]
        public async Task Login_ReturnUrlToAnotherSite_Returns400(string returnUrl)
        {
            HttpResponseMessage response = await CreateClient().GetAsync("/api/auth/login/github?returnUrl=" + Uri.EscapeDataString(returnUrl));
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.DoesNotContain("evil", body);
        }

        [Fact]
        public async Task Login_UnknownProvider_Returns404()
        {
            HttpResponseMessage response = await CreateClient().GetAsync("/api/auth/login/facebook");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // HTTPS: the browser (and HttpClient) only sends a Secure cookie over HTTPS.
        private HttpClient CreateClient()
        {
            return _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
        }

        private static string SignInPath(string provider, string id, string name)
        {
            return $"{TestSignInStartupFilter.Path}?provider={provider}&id={id}&name={Uri.EscapeDataString(name)}";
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

        private static async Task<long?> OwnerOfAsync(AeroUrlDbContext context, string shortCode)
        {
            return await context.ShortUrls
                .Where(shortUrl => shortUrl.ShortCode == shortCode)
                .Select(shortUrl => shortUrl.OwnerId)
                .SingleAsync();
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