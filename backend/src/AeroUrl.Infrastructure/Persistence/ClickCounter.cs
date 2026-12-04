using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Abstractions.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AeroUrl.Infrastructure.Persistence
{
    public class ClickCounter : IClickCounter
    {
        private readonly AeroUrlDbContext _context;

        private readonly TimeProvider _timeProvider;

        public ClickCounter(AeroUrlDbContext context, TimeProvider timeProvider)
        {
            _context = context;
            _timeProvider = timeProvider;
        }

        public async Task<int> RecordAsync(IReadOnlyCollection<ClickEvent> clickEvents, CancellationToken cancellationToken)
        {
            Guid[] eventIds = clickEvents.Select(clickEvent => clickEvent.EventId).ToArray();
            DateTimeOffset now = _timeProvider.GetUtcNow();

            // Both steps in one transaction: either the event is marked AND counted, or neither.
            await using (IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                // 1. Marks the events. ON CONFLICT skips the ones already counted; RETURNING gives only the new ones.
                List<Guid> newEventIds = await _context.Database
                    .SqlQuery<Guid>($"""
                        INSERT INTO processed_click_events (event_id, processed_at)
                        SELECT event_id, {now} FROM unnest({eventIds}) AS event_id
                        ON CONFLICT (event_id) DO NOTHING
                        RETURNING event_id AS "Value"
                        """)
                    .ToListAsync(cancellationToken);

                HashSet<Guid> isNew = newEventIds.ToHashSet();

                // 2. One UPDATE per link: adds its new clicks and keeps the most recent click date.
                IEnumerable<IGrouping<string, ClickEvent>> byLink = clickEvents
                    .Where(clickEvent => isNew.Contains(clickEvent.EventId))
                    .GroupBy(clickEvent => clickEvent.ShortCode);

                foreach (IGrouping<string, ClickEvent> link in byLink)
                {
                    int clicks = link.Count();
                    DateTimeOffset lastClickedAt = link.Max(clickEvent => clickEvent.OccurredAt).ToUniversalTime();

                    // GREATEST ignores NULL, so the first click also works. A link that no longer exists updates nothing.
                    await _context.Database.ExecuteSqlAsync($"""
                        UPDATE short_urls
                        SET click_count = click_count + {clicks},
                            last_clicked_at = GREATEST(last_clicked_at, {lastClickedAt})
                        WHERE short_code = {link.Key}
                        """, cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);

                return newEventIds.Count;
            }
        }

        public async Task<int> DeleteProcessedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        {
            return await _context.Set<ProcessedClickEvent>()
                .Where(processed => processed.ProcessedAt < cutoff)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}