namespace AeroUrl.Application.Exceptions
{
    // Thrown by the repository when the id or the short code is already stored.
    // It usually means the Redis counter went back, so the caller raises it and tries again.
    public class DuplicateShortCodeException : Exception
    {
        public DuplicateShortCodeException(string shortCode, Exception innerException)
            : base($"Short code '{shortCode}' is already in use.", innerException)
        {
            ShortCode = shortCode;
        }

        public string ShortCode { get; }
    }
}