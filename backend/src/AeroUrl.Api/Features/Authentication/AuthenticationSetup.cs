using AeroUrl.Domain.Entities;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;

namespace AeroUrl.Api.Features.Authentication
{
    // Session cookie + Google + GitHub, as decided in T15.
    public static class AuthenticationSetup
    {
        public const string CookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;

        public const string GoogleScheme = GoogleDefaults.AuthenticationScheme;

        public const string GitHubScheme = "GitHub";

        // "__Host-": the browser only accepts it with Secure, Path=/ and no Domain, so no subdomain can overwrite it.
        public const string SessionCookieName = "__Host-aerourl-session";

        public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

        public static IServiceCollection AddAeroUrlAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            OAuthClient google = ReadClient(configuration, "Google");
            OAuthClient gitHub = ReadClient(configuration, "GitHub");

            services.AddAuthentication(CookieScheme)
                .AddCookie(CookieScheme, options =>
                {
                    options.Cookie.Name = SessionCookieName;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.Path = "/";

                    // 7 days, renewed while the person keeps using the site.
                    options.ExpireTimeSpan = SessionLifetime;
                    options.SlidingExpiration = true;

                    // Without this the cookie has no expiry date and is lost when the browser closes.
                    options.Events.OnSigningIn = context =>
                    {
                        context.Properties.IsPersistent = true;

                        return Task.CompletedTask;
                    };

                    // An API answers 401/403 instead of redirecting to a login page.
                    options.Events.OnRedirectToLogin = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;

                        return Task.CompletedTask;
                    };

                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;

                        return Task.CompletedTask;
                    };
                })
                .AddGoogle(GoogleScheme, options =>
                {
                    options.ClientId = google.ClientId;
                    options.ClientSecret = google.ClientSecret;
                    options.SignInScheme = CookieScheme;

                    // Only the id and the name: the e-mail is not requested (T15).
                    options.Scope.Clear();
                    options.Scope.Add("openid");
                    options.Scope.Add("profile");

                    options.Events.OnCreatingTicket = ExternalLogin.OnGoogleTicketAsync;
                    options.Events.OnRemoteFailure = HandleRemoteFailureAsync;
                })
                .AddOAuth(GitHubScheme, options =>
                {
                    options.ClientId = gitHub.ClientId;
                    options.ClientSecret = gitHub.ClientSecret;
                    options.SignInScheme = CookieScheme;
                    options.CallbackPath = "/signin-github";

                    options.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
                    options.TokenEndpoint = "https://github.com/login/oauth/access_token";
                    options.UserInformationEndpoint = ExternalLogin.GitHubUserEndpoint;

                    // No scope: GitHub gives only the public profile, without the e-mail.
                    options.Scope.Clear();

                    options.Events.OnCreatingTicket = ExternalLogin.OnGitHubTicketAsync;
                    options.Events.OnRemoteFailure = HandleRemoteFailureAsync;
                });

            services.AddAuthorization();

            return services;
        }

        // Where the browser lands when the login did not finish; the frontend shows a message (T39).
        public const string LoginFailedPath = "/?login=failed";

        // The person refused at Google/GitHub or the answer was invalid: back to the home page with a fixed flag,
        // never the error text. Before T39 this was a blank 401 page.
        private static Task HandleRemoteFailureAsync(RemoteFailureContext context)
        {
            context.Response.Redirect(LoginFailedPath);
            context.HandleResponse();

            return Task.CompletedTask;
        }

        private static OAuthClient ReadClient(IConfiguration configuration, string provider)
        {
            string? clientId = configuration[$"Authentication:{provider}:ClientId"];
            string? clientSecret = configuration[$"Authentication:{provider}:ClientSecret"];

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                throw new InvalidOperationException(
                    $"Authentication:{provider}:ClientId and Authentication:{provider}:ClientSecret are required (user-secrets).");
            }

            return new OAuthClient(clientId, clientSecret);
        }

        private sealed class OAuthClient
        {
            public OAuthClient(string clientId, string clientSecret)
            {
                ClientId = clientId;
                ClientSecret = clientSecret;
            }

            public string ClientId { get; }

            public string ClientSecret { get; }
        }
    }
}