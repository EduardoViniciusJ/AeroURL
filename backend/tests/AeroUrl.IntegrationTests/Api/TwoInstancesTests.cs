using System.Net;
using System.Text.Json;

using AeroUrl.Api.Features.Authentication;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace AeroUrl.IntegrationTests.Api
{
    // Two Api instances sharing one database, as behind Traefik (T26): a session made by one must work on the other.
    // Own class, so the database starts with no Data Protection key.
    public class TwoInstancesTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _first;

        public TwoInstancesTests(ApiFactory first)
        {
            _first = first;
        }

        [Fact]
        public async Task SessionsWork_OnBothInstances_EvenWhenBothStartWithNoKeyAndSignInAtTheSameTime()
        {
            using (SecondApiInstanceFactory second = new SecondApiInstanceFactory(_first))
            {
                // Both sign in at the same moment with an empty key table: each one may create its own key.
                string[] cookies = await Task.WhenAll(
                    SignInAsync(_first, "8001", "Ana"),
                    SignInAsync(second, "8002", "Bruno"));

                // Each cookie is read by the OTHER instance.
                Assert.Equal("Ana", await CurrentUserNameAsync(second, cookies[0]));
                Assert.Equal("Bruno", await CurrentUserNameAsync(_first, cookies[1]));
            }

            using (AeroUrlDbContext context = CreateContext())
            {
                Assert.True(await context.DataProtectionKeys.AnyAsync());
            }
        }

        // Signs in on one instance and returns the "name=value" of the session cookie it wrote.
        private static async Task<string> SignInAsync(ApiFactory instance, string providerUserId, string name)
        {
            HttpResponseMessage response = await CreateClient(instance).PostAsync(
                $"{TestSignInStartupFilter.Path}?provider=github&id={providerUserId}&name={name}",
                null);
            response.EnsureSuccessStatusCode();

            string setCookie = Assert.Single(
                response.Headers.GetValues("Set-Cookie"),
                value => value.StartsWith(AuthenticationSetup.SessionCookieName + "="));

            return setCookie.Split(';')[0];
        }

        private static async Task<string?> CurrentUserNameAsync(ApiFactory instance, string cookie)
        {
            HttpClient client = CreateClient(instance);
            client.DefaultRequestHeaders.Add("Cookie", cookie);

            HttpResponseMessage response = await client.GetAsync("/api/auth/me");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using (JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                return json.RootElement.GetProperty("displayName").GetString();
            }
        }

        // Without its own cookie store, so only the cookie passed by the test is sent.
        private static HttpClient CreateClient(ApiFactory instance)
        {
            return instance.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = false
            });
        }

        private AeroUrlDbContext CreateContext()
        {
            DbContextOptions<AeroUrlDbContext> options = new DbContextOptionsBuilder<AeroUrlDbContext>()
                .UseNpgsql(_first.PostgresConnectionString)
                .Options;

            return new AeroUrlDbContext(options);
        }
    }
}