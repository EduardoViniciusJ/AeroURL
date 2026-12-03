using System.Globalization;

using AeroUrl.Api.Security;
using AeroUrl.Application.Abstractions.RateLimiting;

namespace AeroUrl.Api.Features.UrlShortening
{
    // Runs before the handler of POST /api/shorten. Every attempt counts, even an invalid URL.
    public class ShortenRateLimitFilter : IEndpointFilter
    {
        private readonly IShortenRateLimiter _rateLimiter;

        public ShortenRateLimitFilter(IShortenRateLimiter rateLimiter)
        {
            _rateLimiter = rateLimiter;
        }

        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            HttpContext httpContext = context.HttpContext;
            string clientKey = ClientIpKey.FromAddress(httpContext.Connection.RemoteIpAddress);

            RateLimitResult result = await _rateLimiter.TryAcquireAsync(clientKey);

            if (result.IsAllowed)
            {
                return await next(context);
            }

            // Whole seconds, at least 1, as the Retry-After header expects.
            int seconds = Math.Max(1, (int)Math.Ceiling(result.RetryAfter.TotalSeconds));
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);

            return TypedResults.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "Too many requests",
                detail: "Too many links created in a short time. Try again later.");
        }
    }
}