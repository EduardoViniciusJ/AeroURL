using System.Data.Common;

using AeroUrl.Application.Exceptions;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

using StackExchange.Redis;

namespace AeroUrl.Api.ErrorHandling
{
    // PostgreSQL or Redis down -> 503 with a generic text. Any other error stays a generic 500.
    public class DependencyUnavailableExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService _problemDetailsService;

        private readonly ILogger<DependencyUnavailableExceptionHandler> _logger;

        public DependencyUnavailableExceptionHandler(
            IProblemDetailsService problemDetailsService,
            ILogger<DependencyUnavailableExceptionHandler> logger)
        {
            _problemDetailsService = problemDetailsService;
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if (!IsDependencyFailure(exception))
            {
                return false;
            }

            // Logged for us; never sent to the client.
            _logger.LogError(exception, "A dependency (database or cache) is unavailable.");

            httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

            ProblemDetailsContext context = new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Service unavailable",
                    Detail = "The service is temporarily unavailable. Try again later."
                }
            };

            return await _problemDetailsService.TryWriteAsync(context);
        }

        // EF Core and Npgsql wrap the real error, so the whole chain is checked.
        private static bool IsDependencyFailure(Exception exception)
        {
            // A repeated code is our failure (counter), not an outage, even though it wraps a database error.
            if (exception is DuplicateShortCodeException)
            {
                return false;
            }

            for (Exception? current = exception; current is not null; current = current.InnerException)
            {
                if (current is DbException || current is RedisException || current is RedisTimeoutException)
                {
                    return true;
                }
            }

            return false;
        }
    }
}