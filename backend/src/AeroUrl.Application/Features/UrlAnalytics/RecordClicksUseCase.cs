using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.UrlAnalytics
{
    // Counts a batch of click events. A repeated event (same eventId) is counted only once (T22).
    public class RecordClicksUseCase
    {
        private readonly IClickCounter _clickCounter;

        public RecordClicksUseCase(IClickCounter clickCounter)
        {
            _clickCounter = clickCounter;
        }

        // Returns how many events were counted now (repeated ones are not).
        public async Task<int> ExecuteAsync(IReadOnlyCollection<ClickEvent> clickEvents, CancellationToken cancellationToken)
        {
            List<ClickEvent> valid = RemoveInvalidAndRepeated(clickEvents);

            if (valid.Count == 0)
            {
                return 0;
            }

            return await _clickCounter.RecordAsync(valid, cancellationToken);
        }

        // The same message can come twice in one batch; the database only sees it once.
        private static List<ClickEvent> RemoveInvalidAndRepeated(IReadOnlyCollection<ClickEvent> clickEvents)
        {
            HashSet<Guid> seen = new HashSet<Guid>();
            List<ClickEvent> valid = new List<ClickEvent>();

            foreach (ClickEvent clickEvent in clickEvents)
            {
                if (clickEvent.ShortCode.Length > ShortUrl.MaxShortCodeLength)
                {
                    continue;
                }

                if (seen.Add(clickEvent.EventId))
                {
                    valid.Add(clickEvent);
                }
            }

            return valid;
        }
    }
}