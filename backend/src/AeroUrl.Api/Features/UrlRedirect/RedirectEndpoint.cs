using AeroUrl.Application.Features.UrlRedirect;

using Microsoft.AspNetCore.Http.HttpResults;

namespace AeroUrl.Api.Features.UrlRedirect
{
    public static class RedirectEndpoint
    {
        public const string Route = "/{shortCode}";

        public static IEndpointRouteBuilder MapRedirectEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(Route, HandleAsync)
                .WithName("RedirectShortUrl");

            return app;
        }

        private static async Task<Results<RedirectHttpResult, ProblemHttpResult>> HandleAsync(
            string shortCode,
            ResolveShortUrlUseCase useCase,
            HttpContext httpContext)
        {
            string? originalUrl = await useCase.ExecuteAsync(shortCode);

            if (originalUrl is null)
            {
                // Fixed text: the requested code is never echoed back.
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Link not found",
                    detail: "This short link does not exist.");
            }

            // Neither the browser nor a proxy may keep the redirect: every click reaches the Api (T20).
            httpContext.Response.Headers.CacheControl = "no-store";

            // 307: temporary, keeps the method. permanent: false + preserveMethod: true.
            return TypedResults.Redirect(ToHeaderSafeUrl(originalUrl), permanent: false, preserveMethod: true);
        }

        // The Location header only accepts ASCII: accents are percent-encoded and the host goes to punycode.
        // This also removes any line break, so the header cannot be split (header injection).
        private static string ToHeaderSafeUrl(string originalUrl)
        {
            Uri uri = new Uri(originalUrl);

            UriBuilder builder = new UriBuilder(uri)
            {
                Host = uri.IdnHost
            };

            return builder.Uri.AbsoluteUri;
        }
    }
}