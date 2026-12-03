using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AeroUrl.IntegrationTests.Api
{
    public class RedirectEndpointTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        private readonly HttpClient _client;

        public RedirectEndpointTests(ApiFactory factory)
        {
            _factory = factory;

            // The test must see the 307 itself, not follow it.
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        [Fact]
        public async Task Get_ExistingCode_Returns307WithLocationAndNoStore()
        {
            string shortCode = await CreateLinkAsync("https://example.com/target");

            HttpResponseMessage response = await _client.GetAsync("/" + shortCode);

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            Assert.Equal("https://example.com/target", response.Headers.Location!.AbsoluteUri);
            Assert.True(response.Headers.CacheControl!.NoStore);
        }

        [Fact]
        public async Task Get_RightAfterCreation_IsServedFromCache()
        {
            string shortCode = await CreateLinkAsync("https://example.com/fresh");

            // Without the row, only the cache filled at creation can answer.
            await DeleteFromDatabaseAsync(shortCode);

            HttpResponseMessage response = await _client.GetAsync("/" + shortCode);

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        }

        [Fact]
        public async Task Get_SecondAccess_DoesNotNeedDatabase()
        {
            // Inserted straight in the database, so the cache starts empty.
            string shortCode = await InsertInDatabaseAsync("https://example.com/second");

            HttpResponseMessage first = await _client.GetAsync("/" + shortCode);
            await DeleteFromDatabaseAsync(shortCode);
            HttpResponseMessage second = await _client.GetAsync("/" + shortCode);

            Assert.Equal(HttpStatusCode.TemporaryRedirect, first.StatusCode);
            Assert.Equal(HttpStatusCode.TemporaryRedirect, second.StatusCode);
        }

        [Fact]
        public async Task Get_UnknownCode_Returns404AndRemembersIt()
        {
            string shortCode = Encode(900_000_001);

            HttpResponseMessage first = await _client.GetAsync("/" + shortCode);

            // The link appears in the database behind the Api's back; the "not found" mark still answers.
            await InsertInDatabaseAsync("https://example.com/late", 900_000_001);
            HttpResponseMessage second = await _client.GetAsync("/" + shortCode);

            Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
            Assert.Equal("application/problem+json", first.Content.Headers.ContentType!.MediaType);
        }

        [Theory]
        [InlineData("favicon.ico")]
        [InlineData("x")]
        [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        [InlineData("%3Cscript%3E")]
        public async Task Get_MalformedCode_Returns404WithoutEchoingIt(string path)
        {
            HttpResponseMessage response = await _client.GetAsync("/" + path);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain("script", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Get_UrlWithAccents_SendsAsciiLocation()
        {
            string shortCode = await CreateLinkAsync("https://exemplo.com/ação?q=café");

            HttpResponseMessage response = await _client.GetAsync("/" + shortCode);

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            Assert.Equal("https://exemplo.com/a%C3%A7%C3%A3o?q=caf%C3%A9", response.Headers.Location!.OriginalString);
        }

        private async Task<string> CreateLinkAsync(string url)
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync("/api/shorten", new { url });
            response.EnsureSuccessStatusCode();

            JsonElement body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

            return body.GetProperty("shortCode").GetString()!;
        }

        private async Task<string> InsertInDatabaseAsync(string url, long? id = null)
        {
            long linkId = id ?? Random.Shared.NextInt64(1_000_000_000, 2_000_000_000);
            string shortCode = Encode(linkId);

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                AeroUrlDbContext context = scope.ServiceProvider.GetRequiredService<AeroUrlDbContext>();
                context.ShortUrls.Add(new ShortUrl(linkId, shortCode, url, DateTimeOffset.UtcNow));
                await context.SaveChangesAsync();
            }

            return shortCode;
        }

        private async Task DeleteFromDatabaseAsync(string shortCode)
        {
            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                AeroUrlDbContext context = scope.ServiceProvider.GetRequiredService<AeroUrlDbContext>();
                await context.ShortUrls.Where(link => link.ShortCode == shortCode).ExecuteDeleteAsync();
            }
        }

        private string Encode(long id)
        {
            return _factory.Services.GetRequiredService<IShortCodeEncoder>().Encode(id);
        }
    }
}