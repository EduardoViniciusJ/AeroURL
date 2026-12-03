namespace AeroUrl.Application.Abstractions.Messaging
{
    // One redirect. Nothing about who clicked (no IP, browser or referer): T09 privacy rule.
    public class ClickEvent
    {
        public ClickEvent(Guid eventId, string shortCode, DateTimeOffset occurredAt)
        {
            EventId = eventId;
            ShortCode = shortCode;
            OccurredAt = occurredAt;
        }

        // Unique per click; the Worker uses it to ignore a message delivered twice (T22).
        public Guid EventId { get; }

        public string ShortCode { get; }

        public DateTimeOffset OccurredAt { get; }
    }
}