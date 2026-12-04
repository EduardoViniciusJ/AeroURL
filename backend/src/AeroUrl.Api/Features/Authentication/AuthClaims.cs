using System.Globalization;
using System.Security.Claims;

using AeroUrl.Domain.Entities;

namespace AeroUrl.Api.Features.Authentication
{
    // What goes inside the session cookie: the internal user id, the name and the provider. Nothing else.
    public static class AuthClaims
    {
        public const string ProviderClaim = "aerourl:provider";

        public static ClaimsPrincipal CreatePrincipal(User user, LoginProvider provider, string authenticationType)
        {
            Claim[] claims = new Claim[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, user.DisplayName),
                new Claim(ProviderClaim, provider.ToString().ToLowerInvariant())
            };

            return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType));
        }

        // The logged-in user's id, or null for an anonymous request.
        public static long? GetUserId(ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            string? value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long userId) && userId > 0)
            {
                return userId;
            }

            return null;
        }
    }
}