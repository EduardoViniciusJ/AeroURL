using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AeroUrl.Api.Features.Authentication
{
    public static class AuthEndpoints
    {
        public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
        {
            RouteGroupBuilder group = app.MapGroup("/api/auth");

            // Sends the browser to Google or GitHub. Their answer comes back to /signin-google or /signin-github.
            group.MapGet("/login/{provider}", Login)
                .WithName("Login");

            // Cast to Delegate: with only HttpContext the method looks like a RequestDelegate and the 204 would be lost.
            group.MapPost("/logout", (Delegate)LogoutAsync)
                .WithName("Logout");

            group.MapGet("/me", Me)
                .WithName("CurrentUser")
                .RequireAuthorization();

            return app;
        }

        private static Results<ChallengeHttpResult, ProblemHttpResult> Login(string provider, string? returnUrl)
        {
            string? scheme = ToScheme(provider);

            if (scheme is null)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Unknown provider",
                    detail: "Use google or github.");
            }

            string target = returnUrl ?? LocalReturnUrl.Default;

            if (!LocalReturnUrl.IsSafe(target))
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid return URL",
                    detail: "The return URL must be a page of this site, starting with a single /.");
            }

            AuthenticationProperties properties = new AuthenticationProperties
            {
                RedirectUri = target
            };

            return TypedResults.Challenge(properties, new[] { scheme });
        }

        // POST, not GET: a link or an image on another site cannot log the person out.
        private static async Task<NoContent> LogoutAsync(HttpContext httpContext)
        {
            await httpContext.SignOutAsync(AuthenticationSetup.CookieScheme);

            return TypedResults.NoContent();
        }

        private static Ok<CurrentUserResponse> Me(ClaimsPrincipal user)
        {
            CurrentUserResponse response = new CurrentUserResponse(
                user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                user.FindFirstValue(AuthClaims.ProviderClaim) ?? string.Empty);

            return TypedResults.Ok(response);
        }

        private static string? ToScheme(string provider)
        {
            switch (provider.ToLowerInvariant())
            {
                case "google":
                    return AuthenticationSetup.GoogleScheme;
                case "github":
                    return AuthenticationSetup.GitHubScheme;
                default:
                    return null;
            }
        }
    }
}