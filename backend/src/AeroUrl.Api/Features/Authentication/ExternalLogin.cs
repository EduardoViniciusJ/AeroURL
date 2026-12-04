using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

using AeroUrl.Application.Features.Authentication;
using AeroUrl.Domain.Entities;

using Microsoft.AspNetCore.Authentication.OAuth;

namespace AeroUrl.Api.Features.Authentication
{
    // Runs when Google or GitHub sends the person back: finds or creates the user and builds the session.
    public static class ExternalLogin
    {
        public const string GitHubUserEndpoint = "https://api.github.com/user";

        public static Task OnGoogleTicketAsync(OAuthCreatingTicketContext context)
        {
            // The Google handler already read the profile into claims ("sub" and "name").
            string? providerUserId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            string? displayName = context.Principal?.FindFirstValue(ClaimTypes.Name);

            return SignInAsync(context, LoginProvider.Google, providerUserId, displayName);
        }

        public static async Task OnGitHubTicketAsync(OAuthCreatingTicketContext context)
        {
            // The generic OAuth handler only gets a token; the profile is read from the GitHub API.
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                request.Headers.UserAgent.Add(new ProductInfoHeaderValue("AeroUrl", "1.0"));

                using (HttpResponseMessage response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted))
                {
                    response.EnsureSuccessStatusCode();

                    using (JsonDocument profile = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted)))
                    {
                        JsonElement root = profile.RootElement;

                        // "id" is the stable number; "login" can be renamed by the user.
                        string? providerUserId = root.TryGetProperty("id", out JsonElement id) && id.ValueKind == JsonValueKind.Number
                            ? id.GetInt64().ToString(System.Globalization.CultureInfo.InvariantCulture)
                            : null;

                        string? displayName = ReadString(root, "name") ?? ReadString(root, "login");

                        await SignInAsync(context, LoginProvider.GitHub, providerUserId, displayName);
                    }
                }
            }
        }

        private static async Task SignInAsync(
            OAuthCreatingTicketContext context,
            LoginProvider provider,
            string? providerUserId,
            string? displayName)
        {
            if (string.IsNullOrWhiteSpace(providerUserId) || providerUserId.Length > UserLogin.MaxProviderUserIdLength)
            {
                context.Fail("The provider did not send a valid user id.");

                return;
            }

            SignInExternalUserUseCase useCase = context.HttpContext.RequestServices.GetRequiredService<SignInExternalUserUseCase>();
            User user = await useCase.ExecuteAsync(provider, providerUserId, displayName);

            // The provider's claims (and its e-mail) are thrown away: the cookie keeps only our own claims.
            context.Principal = AuthClaims.CreatePrincipal(user, provider, AuthenticationSetup.CookieScheme);
        }

        private static string? ReadString(JsonElement root, string name)
        {
            return root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
    }
}