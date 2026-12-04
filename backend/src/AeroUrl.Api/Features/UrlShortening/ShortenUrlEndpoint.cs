using System.Security.Claims;

using AeroUrl.Api.Features.Authentication;
using AeroUrl.Application.Features.UrlShortening;
using AeroUrl.Domain.Entities;
using AeroUrl.Domain.Rules;

using Microsoft.AspNetCore.Http.HttpResults;

namespace AeroUrl.Api.Features.UrlShortening
{
    public static class ShortenUrlEndpoint
    {
        public const string Route = "/api/shorten";

        public static IEndpointRouteBuilder MapShortenUrlEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapPost(Route, HandleAsync)
                .WithName("ShortenUrl")
                .AddEndpointFilter<ShortenRateLimitFilter>();

            return app;
        }

        private static async Task<Results<Created<ShortenUrlResponse>, ProblemHttpResult>> HandleAsync(
            ShortenUrlRequest request,
            ShortenUrlUseCase useCase,
            ShortenUrlOptions options,
            ClaimsPrincipal user)
        {
            // Public endpoint: with a session the link gets an owner, without one it stays anonymous (T16).
            ShortenUrlResult result = await useCase.ExecuteAsync(request.Url ?? string.Empty, AuthClaims.GetUserId(user));

            if (!result.IsSuccess)
            {
                return InvalidUrl(result.Error);
            }

            ShortUrl shortUrl = result.ShortUrl!;
            Uri link = options.BuildShortUrl(shortUrl.ShortCode);

            ShortenUrlResponse response = new ShortenUrlResponse(
                shortUrl.ShortCode,
                link.AbsoluteUri,
                shortUrl.OriginalUrl,
                shortUrl.CreatedAt);

            return TypedResults.Created(link, response);
        }

        // Fixed texts: the sent URL is never echoed back in an error.
        private static ProblemHttpResult InvalidUrl(UrlError error)
        {
            Dictionary<string, object?> extensions = new Dictionary<string, object?>
            {
                ["errorCode"] = error.ToString()
            };

            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid URL",
                detail: DescribeError(error),
                extensions: extensions);
        }

        private static string DescribeError(UrlError error)
        {
            switch (error)
            {
                case UrlError.Empty:
                    return "The URL is required.";
                case UrlError.TooLong:
                    return $"The URL must have at most {UrlRules.MaxLength} characters.";
                case UrlError.NotAbsolute:
                    return "The URL must be a complete address, such as https://example.com/page.";
                case UrlError.UnsupportedScheme:
                    return "Only http and https addresses are accepted.";
                case UrlError.HasCredentials:
                    return "Addresses with a user name or password are not accepted.";
                case UrlError.LocalAddress:
                    return "Local and private network addresses are not accepted.";
                case UrlError.OwnDomain:
                    return "Links to this shortener are not accepted.";
                default:
                    return "The URL is not valid.";
            }
        }
    }
}