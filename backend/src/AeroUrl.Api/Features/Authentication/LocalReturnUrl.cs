namespace AeroUrl.Api.Features.Authentication
{
    // After the login the browser goes back only to a page of this site, never to another one (open redirect, T15).
    public static class LocalReturnUrl
    {
        public const string Default = "/";

        private const int MaxLength = 2048;

        public static bool IsSafe(string? returnUrl)
        {
            if (string.IsNullOrEmpty(returnUrl) || returnUrl.Length > MaxLength)
            {
                return false;
            }

            // Must start with one "/". "//evil.com" and "/\evil.com" are read by browsers as another site.
            if (returnUrl[0] != '/')
            {
                return false;
            }

            if (returnUrl.Length > 1 && (returnUrl[1] == '/' || returnUrl[1] == '\\'))
            {
                return false;
            }

            // No line breaks or other control characters (header injection).
            return !returnUrl.Any(char.IsControl);
        }
    }
}