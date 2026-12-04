using AeroUrl.Application.Abstractions.Messaging;

namespace AeroUrl.Application.Abstractions.Persistence
{
    // Adds clicks to the links and remembers which events were already counted (T22).
    public interface IClickCounter
    {
        // In one transaction: ignores events already processed and adds the new ones to their links.
        // Returns how many events were new.
        Task<int> RecordAsync(IReadOnlyCollection<ClickEvent> clickEvents, CancellationToken cancellationToken);

        // Forgets processed events older than the cutoff. Returns how many were deleted.
        Task<int> DeleteProcessedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
    }
}