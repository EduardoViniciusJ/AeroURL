namespace AeroUrl.Application.Abstractions.RateLimiting
{
    public class RateLimitResult
    {
        private RateLimitResult(bool isAllowed, TimeSpan retryAfter)
        {
            IsAllowed = isAllowed;
            RetryAfter = retryAfter;
        }

        public bool IsAllowed { get; }

        // How long until the window ends. Zero when allowed.
        public TimeSpan RetryAfter { get; }

        public static RateLimitResult Allowed()
        {
            return new RateLimitResult(true, TimeSpan.Zero);
        }

        public static RateLimitResult Rejected(TimeSpan retryAfter)
        {
            return new RateLimitResult(false, retryAfter);
        }
    }
}