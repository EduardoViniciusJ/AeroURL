namespace AeroUrl.Worker.Messaging
{
    // One message received from RabbitMQ and not yet acknowledged.
    public class ClickDelivery
    {
        public ClickDelivery(ulong deliveryTag, byte[] body)
        {
            DeliveryTag = deliveryTag;
            Body = body;
        }

        // Number RabbitMQ uses to know which message an ack or a reject refers to.
        public ulong DeliveryTag { get; }

        public byte[] Body { get; }
    }
}