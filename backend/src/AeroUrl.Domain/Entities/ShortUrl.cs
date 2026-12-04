using AeroUrl.Domain.Rules;

namespace AeroUrl.Domain.Entities
{
    public class ShortUrl
    {
        // Column limit of short_code; longer codes are refused without any lookup (T20).
        public const int MaxShortCodeLength = 16;

        public ShortUrl(long id, string shortCode, string originalUrl, DateTimeOffset createdAt, long? ownerId = null)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Id must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(shortCode))
            {
                throw new ArgumentException("Short code is required.", nameof(shortCode));
            }

            if (!UrlRules.IsValid(originalUrl))
            {
                throw new ArgumentException("URL must be an absolute http or https address.", nameof(originalUrl));
            }

            if (createdAt.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException("Creation date must be in UTC.", nameof(createdAt));
            }

            // Anonymous links have no owner (T09); a logged-in user owns the links created (T16).
            if (ownerId is not null && ownerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ownerId), "Owner id must be greater than zero.");
            }

            Id = id;
            ShortCode = shortCode;
            OriginalUrl = originalUrl;
            CreatedAt = createdAt;
            OwnerId = ownerId;
        }

        public long Id { get; private set; }

        public string ShortCode { get; private set; }

        public string OriginalUrl { get; private set; }

        public DateTimeOffset CreatedAt { get; private set; }

        public long ClickCount { get; private set; }

        public DateTimeOffset? LastClickedAt { get; private set; }

        public long? OwnerId { get; private set; }
    }
}