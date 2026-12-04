using AeroUrl.Application.Abstractions.Persistence;

namespace AeroUrl.Application.Features.UrlAnalytics
{
    // Deletes old processed event ids. A duplicate arrives within minutes, so 7 days is plenty (T22).
    public class PurgeProcessedClicksUseCase
    {
        public static readonly TimeSpan KeepFor = TimeSpan.FromDays(7);

        private readonly IClickCounter _clickCounter;

        private readonly TimeProvider _timeProvider;

        public PurgeProcessedClicksUseCase(IClickCounter clickCounter, TimeProvider timeProvider)
        {
            _clickCounter = clickCounter;
            _timeProvider = timeProvider;
        }

        // Returns how many old events were deleted.
        public async Task<int> ExecuteAsync(CancellationToken cancellationToken)
        {
            DateTimeOffset cutoff = _timeProvider.GetUtcNow() - KeepFor;

            return await _clickCounter.DeleteProcessedBeforeAsync(cutoff, cancellationToken);
        }
    }
}