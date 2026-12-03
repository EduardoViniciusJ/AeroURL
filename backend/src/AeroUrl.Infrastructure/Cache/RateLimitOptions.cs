namespace AeroUrl.Infrastructure.Cache
{
    public class RateLimitOptions
    {
        public const string SectionName = "RateLimit";

        // Shortest accepted secret: 32 characters.
        public const int MinKeySecretLength = 32;

        // Creations allowed per client in one window (T17: 10).
        public int PermitLimit { get; set; }

        // Window length (T17: 1 minute).
        public TimeSpan Window { get; set; }

        // HMAC key: the IP is never stored in Redis, only its keyed hash. Kept in user-secrets.
        public string KeySecret { get; set; } = string.Empty;
    }
}