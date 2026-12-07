using AeroUrl.Api.ErrorHandling;
using AeroUrl.Api.Features.Authentication;
using AeroUrl.Api.Features.UrlAnalytics;
using AeroUrl.Api.Features.UrlManagement;
using AeroUrl.Api.Features.UrlRedirect;
using AeroUrl.Api.Features.UrlShortening;
using AeroUrl.Api.Health;
using AeroUrl.Api.Messaging;
using AeroUrl.Api.Security;
using AeroUrl.Api.Startup;
using AeroUrl.Application;
using AeroUrl.Application.Features.UrlShortening;
using AeroUrl.Infrastructure;

namespace AeroUrl.Api
{
    public class Program
    {
        // A URL of 4,096 characters, even escaped in JSON (up to 6 bytes each), fits with room to spare.
        public const long MaxRequestBodyBytes = 32 * 1024;

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            // Does not tell attackers which web server is running.
            builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

            ShortenUrlOptions shortenUrlOptions = ReadShortenUrlOptions(builder.Configuration);

            builder.Services.AddApplication(shortenUrlOptions);
            builder.Services.AddInfrastructure(builder.Configuration);

            // Session cookie with Google and GitHub login (T15).
            builder.Services.AddAeroUrlAuthentication(builder.Configuration);

            // Publishes click events to RabbitMQ in the background; the redirect never waits for it (T22).
            builder.Services.AddHostedService<ClickEventPublisherService>();

            // Real client IP and scheme behind Traefik, trusted only from the configured proxy networks (T26).
            builder.Services.AddAeroUrlForwardedHeaders(builder.Configuration);

            // /health/live for Traefik and /health/ready for people and monitoring (T28).
            builder.Services.AddAeroUrlHealthChecks();

            // Every error answer is Problem Details (RFC 9457), without internal details.
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<DependencyUnavailableExceptionHandler>();

            WebApplication app = builder.Build();

            // Recovery A: the counter is fixed before the first request.
            await IdCounterStartup.RunAsync(app.Services);

            app.UseAeroUrlForwardedHeaders(app.Configuration);
            app.UseExceptionHandler();
            app.UseStatusCodePages();
            app.UseSecurityHeaders();

            // Behind Vercel in production: only requests with the shared secret, host from PublicBaseUrl (T42).
            app.UseEdgeProxyGate(app.Configuration, shortenUrlOptions.PublicBaseUrl);

            app.UseRequestBodyLimit(MaxRequestBodyBytes);
            app.UseAuthentication();
            app.UseCsrfHeaderCheck();
            app.UseAuthorization();

            app.MapHealthEndpoints();
            app.MapAuthEndpoints();
            app.MapShortenUrlEndpoint();
            app.MapLinkStatsEndpoint();
            app.MapMyLinksEndpoints();
            app.MapRedirectEndpoint();

            await app.RunAsync();
        }

        private static ShortenUrlOptions ReadShortenUrlOptions(IConfiguration configuration)
        {
            string? value = configuration[ShortenUrlOptions.PublicBaseUrlKey];

            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? publicBaseUrl))
            {
                throw new InvalidOperationException(
                    $"{ShortenUrlOptions.PublicBaseUrlKey} is missing or invalid. Use an absolute address, for example https://aero.url/.");
            }

            return new ShortenUrlOptions(publicBaseUrl);
        }
    }
}