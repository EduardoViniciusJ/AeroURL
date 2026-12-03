using RabbitMQ.Client;

namespace AeroUrl.Infrastructure.Messaging
{
    // Exchanges and queues of the click events (T22). Declaring is idempotent: the Api and the Worker both call it.
    public static class ClickEventTopology
    {
        public const string Exchange = "aerourl.clicks";

        public const string Queue = "clicks.count";

        public const string RoutingKey = "click.recorded";

        public const string DeadLetterExchange = "aerourl.clicks.dead";

        public const string DeadLetterQueue = "clicks.count.dead";

        // After this many deliveries, a message that keeps failing goes to the dead letter queue.
        public const int DeliveryLimit = 5;

        public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken)
        {
            Dictionary<string, object?> quorum = new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum"
            };

            // Dead letters first, so the main queue can point to them.
            await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);
            await channel.QueueDeclareAsync(DeadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: quorum, cancellationToken: cancellationToken);
            await channel.QueueBindAsync(DeadLetterQueue, DeadLetterExchange, RoutingKey, cancellationToken: cancellationToken);

            Dictionary<string, object?> mainQueue = new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum",
                ["x-delivery-limit"] = DeliveryLimit,
                ["x-dead-letter-exchange"] = DeadLetterExchange
            };

            await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);
            await channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false, arguments: mainQueue, cancellationToken: cancellationToken);
            await channel.QueueBindAsync(Queue, Exchange, RoutingKey, cancellationToken: cancellationToken);
        }
    }
}