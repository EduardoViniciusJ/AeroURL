using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AeroUrl.Api.Health
{
    // Health endpoints (T28):
    //   /health/live  - the process answers. Used by Traefik to take a broken instance out of the balancing.
    //                   It checks no dependency: a database down affects every instance alike.
    //   /health/ready - Postgres, Redis and RabbitMQ answer. For people and monitoring, cached for 10 s.
    // Both answer only "Healthy" or "Unhealthy": no host, port or error text, because they are public.
    public static class HealthSetup
    {
        public const string LivePath = "/health/live";

        public const string ReadyPath = "/health/ready";

        public static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(2);

        public static IServiceCollection AddAeroUrlHealthChecks(this IServiceCollection services)
        {
            services.AddHealthChecks()
                .AddCheck<PostgresHealthCheck>("postgres", HealthStatus.Unhealthy, Array.Empty<string>(), CheckTimeout)
                .AddCheck<RedisHealthCheck>("redis", HealthStatus.Unhealthy, Array.Empty<string>(), CheckTimeout)
                .AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Unhealthy, Array.Empty<string>(), CheckTimeout);

            services.AddSingleton<ReadinessProbe>();

            return services;
        }

        public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
        {
            // No check runs: answering at all proves the process and the request pipeline work.
            app.MapHealthChecks(LivePath, new HealthCheckOptions
            {
                Predicate = registration => false
            });

            app.MapGet(ReadyPath, ReadyAsync)
                .WithName("Readiness");

            return app;
        }

        private static async Task<IResult> ReadyAsync(ReadinessProbe probe, HttpContext httpContext)
        {
            HealthStatus status = await probe.GetStatusAsync();

            httpContext.Response.Headers.CacheControl = "no-store";

            if (status == HealthStatus.Healthy)
            {
                return Results.Text("Healthy", "text/plain", statusCode: StatusCodes.Status200OK);
            }

            return Results.Text("Unhealthy", "text/plain", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}