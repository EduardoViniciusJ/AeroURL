using System.Threading.Channels;

using AeroUrl.Application.Abstractions.Messaging;

namespace AeroUrl.Infrastructure.Messaging
{
    // Bounded in-memory queue: the redirect writes, the background publisher reads (T22).
    public class ClickEventChannel : IClickEventQueue
    {
        public const int DefaultCapacity = 10_000;

        private readonly Channel<ClickEvent> _channel;

        private long _droppedCount;

        public ClickEventChannel()
            : this(DefaultCapacity)
        {
        }

        public ClickEventChannel(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
            }

            // Wait mode + TryWrite: a full queue makes TryWrite return false right away (never blocks the click).
            _channel = Channel.CreateBounded<ClickEvent>(new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });
        }

        public ChannelReader<ClickEvent> Reader
        {
            get { return _channel.Reader; }
        }

        public bool TryEnqueue(ClickEvent clickEvent)
        {
            if (_channel.Writer.TryWrite(clickEvent))
            {
                return true;
            }

            Interlocked.Increment(ref _droppedCount);

            return false;
        }

        // How many events were dropped since the last call. Used for one warning instead of one per click.
        public long TakeDroppedCount()
        {
            return Interlocked.Exchange(ref _droppedCount, 0);
        }
    }
}