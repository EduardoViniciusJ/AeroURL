using System.Globalization;
using System.Security.Claims;

using AeroUrl.Api.Features.Authentication;
using AeroUrl.Application.Features.UrlManagement;
using AeroUrl.Application.Features.UrlShortening;
using AeroUrl.Domain.Entities;

using Microsoft.AspNetCore.Http.HttpResults;

namespace AeroUrl.Api.Features.UrlManagement
{
    // The signed-in user's own links: list and delete (T29).
    public static class MyLinksEndpoints
    {
        public const string ListRoute = "/api/urls";

        public const string DeleteRoute = "/api/urls/{shortCode}";

        public static IEndpointRouteBuilder MapMyLinksEndpoints(this IEndpointRouteBuilder app)
        {
            // Without a session the authorization middleware answers 401 before this code runs.
            app.MapGet(ListRoute, ListAsync)
                .WithName("ListMyLinks")
                .RequireAuthorization();

            app.MapDelete(DeleteRoute, DeleteAsync)
                .WithName("DeleteLink")
                .RequireAuthorization();

            return app;
        }

        // after and limit come as text and are parsed here: a bad value gets our fixed 400, never an echo of the input.
        private static async Task<Results<Ok<MyLinksPageResponse>, ProblemHttpResult>> ListAsync(
            string? after,
            string? limit,
            ListMyLinksUseCase useCase,
            ShortenUrlOptions options,
            ClaimsPrincipal user,
            HttpContext httpContext)
        {
            // Private data: neither the browser nor a proxy may keep it.
            httpContext.Response.Headers.CacheControl = "no-store";

            long? userId = AuthClaims.GetUserId(user);

            if (userId is null)
            {
                return Unauthorized();
            }

            int pageSize = ListMyLinksUseCase.DefaultPageSize;

            if (limit is not null && !int.TryParse(limit, NumberStyles.None, CultureInfo.InvariantCulture, out pageSize))
            {
                return InvalidPage();
            }

            ListMyLinksResult result = await useCase.ExecuteAsync(userId.Value, after, pageSize);

            if (!result.IsValid)
            {
                return InvalidPage();
            }

            List<MyLinkResponse> items = result.Links
                .Select(shortUrl => ToResponse(shortUrl, options))
                .ToList();

            return TypedResults.Ok(new MyLinksPageResponse(items, result.NextCursor));
        }

        private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
            string shortCode,
            DeleteLinkUseCase useCase,
            ClaimsPrincipal user,
            HttpContext httpContext)
        {
            httpContext.Response.Headers.CacheControl = "no-store";

            long? userId = AuthClaims.GetUserId(user);

            if (userId is null)
            {
                return Unauthorized();
            }

            DeleteLinkResult result = await useCase.ExecuteAsync(shortCode, userId.Value);

            if (result == DeleteLinkResult.Deleted)
            {
                return TypedResults.NoContent();
            }

            if (result == DeleteLinkResult.CacheUnavailable)
            {
                // Same text as every other outage (DependencyUnavailableExceptionHandler).
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Service unavailable",
                    detail: "The service is temporarily unavailable. Try again later.");
            }

            // Same answer for "does not exist", "anonymous" and "not yours"; the code is never echoed back.
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Link not found",
                detail: "This short link does not exist.");
        }

        private static MyLinkResponse ToResponse(ShortUrl shortUrl, ShortenUrlOptions options)
        {
            return new MyLinkResponse(
                shortUrl.ShortCode,
                options.BuildShortUrl(shortUrl.ShortCode).AbsoluteUri,
                shortUrl.OriginalUrl,
                shortUrl.ClickCount,
                shortUrl.LastClickedAt,
                shortUrl.CreatedAt);
        }

        private static ProblemHttpResult Unauthorized()
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: "Sign in to see your links.");
        }

        private static ProblemHttpResult InvalidPage()
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid page",
                detail: $"Use a cursor returned by this endpoint and a limit from 1 to {ListMyLinksUseCase.MaxPageSize}.");
        }
    }
}