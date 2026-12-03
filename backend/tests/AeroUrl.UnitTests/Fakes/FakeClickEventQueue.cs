using AeroUrl.Application.Abstractions.Messaging;

namespace AeroUrl.UnitTests.Fakes
{
    // Keeps the events in a list so tests can check what the redirect recorded.
    public class FakeClickEventQueue : IClickEventQueue
    {
        private readonly List<ClickEvent> _events = new List<ClickEvent>();

        public IReadOnlyList<ClickEvent> Events
        {
            get { return _events; }
        }

        public bool TryEnqueue(ClickEvent clickEvent)
        {
            _events.Add(clickEvent);

            return true;
        }
    }
}