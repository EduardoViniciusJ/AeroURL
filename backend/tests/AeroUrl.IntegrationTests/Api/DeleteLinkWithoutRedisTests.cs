using System.Net;
using System.Text.Json;

using AeroUrl.Api.Security;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AeroUrl.IntegrationTests.Api
{
    // Redis down: deleting must refuse, or the link would keep redirecting from the cache for hours.
    public class DeleteLinkWithoutRedisTests : IClassFixture<RedisDownApiFactory>
    {
        private readonly RedisDownApiFactory _factory;

        public DeleteLinkWithoutRedisTests(RedisDownApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Delete_RedisDown_Returns503GenericAndKeepsTheLink()
        {
            HttpClient owner = await SignInAsync("7001", "Ana");
            string code = await AddOwnedLinkAsync("7001");

            HttpResponseMessage response = await owner.DeleteAsync("/api/urls/" + code);
            string text = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.DoesNotContain("Redis", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("127.0.0.1", text);

            using (JsonDocument json = JsonDocument.Parse(text))
            {
                Assert.Equal("Service unavailable", json.RootElement.GetProperty("title").GetString());
            }

            using (AeroUrlDbContext context = CreateContext())
            {
                Assert.True(await context.ShortUrls.AnyAsync(shortUrl => shortUrl.ShortCode == code));
            }
        }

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

        // Creating a link needs Redis (id counter), so the link is written straight into the database.
        private async Task<string> AddOwnedLinkAsync(string providerUserId)
        {
            using (AeroUrlDbContext context = CreateContext())
            {
                long ownerId = await context.Database
                    .SqlQuery<long>($"SELECT user_id AS \"Value\" FROM user_logins WHERE provider_user_id = {providerUserId}")
                    .SingleAsync();

                // Encoded by the API's own encoder, so the code is well formed.
                string code = _factory.Services.GetRequiredService<IShortCodeEncoder>().Encode(900_001);
                context.ShortUrls.Add(new ShortUrl(900_001, code, "https://example.com/kept", DateTimeOffset.UtcNow, ownerId));
                await context.SaveChangesAsync();

                return code;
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