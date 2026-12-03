namespace AeroUrl.Application.Abstractions.Messaging
{
    // In-memory queue between the redirect and the RabbitMQ publisher (T22).
    public interface IClickEventQueue
    {
        // Never waits and never throws. Returns false when the queue is full and the event was dropped.
        bool TryEnqueue(ClickEvent clickEvent);
    }
}