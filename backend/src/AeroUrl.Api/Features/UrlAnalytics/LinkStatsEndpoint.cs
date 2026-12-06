using System.Security.Claims;

using AeroUrl.Api.Features.Authentication;
using AeroUrl.Application.Features.UrlAnalytics;
using AeroUrl.Domain.Entities;

using Microsoft.AspNetCore.Http.HttpResults;

namespace AeroUrl.Api.Features.UrlAnalytics
{
    public static class LinkStatsEndpoint
    {
        public const string Route = "/api/urls/{shortCode}/stats";

        public static IEndpointRouteBuilder MapLinkStatsEndpoint(this IEndpointRouteBuilder app)
        {
            // Without a session the authorization middleware answers 401 before this code runs.
            app.MapGet(Route, HandleAsync)
                .WithName("GetLinkStats")
                .RequireAuthorization();

            return app;
        }

        private static async Task<Results<Ok<LinkStatsResponse>, ProblemHttpResult>> HandleAsync(
            string shortCode,
            GetLinkStatsUseCase useCase,
            ClaimsPrincipal user,
            HttpContext httpContext)
        {
            // Private data: neither the browser nor a proxy may keep it.
            httpContext.Response.Headers.CacheControl = "no-store";

            long? userId = AuthClaims.GetUserId(user);

            if (userId is null)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Unauthorized",
                    detail: "Sign in to see the statistics of your links.");
            }

            ShortUrl? shortUrl = await useCase.ExecuteAsync(shortCode, userId.Value);

            if (shortUrl is null)
            {
                // Same answer for "does not exist" and "not yours": the code is never echoed back.
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Link not found",
                    detail: "This short link does not exist.");
            }

            LinkStatsResponse response = new LinkStatsResponse(
                shortUrl.ShortCode,
                shortUrl.ClickCount,
                shortUrl.LastClickedAt,
                shortUrl.CreatedAt);

            return TypedResults.Ok(response);
        }
    }
}