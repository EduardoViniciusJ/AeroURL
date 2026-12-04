using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Abstractions.Persistence;

namespace AeroUrl.UnitTests.Fakes
{
    // Remembers what the use cases sent to the database.
    public class FakeClickCounter : IClickCounter
    {
        private readonly List<IReadOnlyCollection<ClickEvent>> _recordedBatches = new List<IReadOnlyCollection<ClickEvent>>();

        public IReadOnlyList<IReadOnlyCollection<ClickEvent>> RecordedBatches
        {
            get { return _recordedBatches; }
        }

        public DateTimeOffset? LastCutoff { get; private set; }

        public Task<int> RecordAsync(IReadOnlyCollection<ClickEvent> clickEvents, CancellationToken cancellationToken)
        {
            _recordedBatches.Add(clickEvents);

            return Task.FromResult(clickEvents.Count);
        }

        public Task<int> DeleteProcessedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        {
            LastCutoff = cutoff;

            return Task.FromResult(0);
        }
    }
}