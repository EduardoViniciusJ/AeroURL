namespace AeroUrl.Application.Abstractions.RateLimiting
{
    // Counts link creations per client in a fixed window (T17: 10 per minute).
    public interface IShortenRateLimiter
    {
        // clientKey identifies the client (e.g. its IP). Every call counts, allowed or not.
        Task<RateLimitResult> TryAcquireAsync(string clientKey);
    }
}