namespace AeroUrl.Infrastructure.Persistence
{
    // One click event already counted. Only exists to ignore the same message delivered twice (T22).
    // Lives in Infrastructure, not in the Domain: it is a detail of how messages are processed.
    public class ProcessedClickEvent
    {
        public ProcessedClickEvent(Guid eventId, DateTimeOffset processedAt)
        {
            EventId = eventId;
            ProcessedAt = processedAt;
        }

        public Guid EventId { get; private set; }

        public DateTimeOffset ProcessedAt { get; private set; }
    }
}