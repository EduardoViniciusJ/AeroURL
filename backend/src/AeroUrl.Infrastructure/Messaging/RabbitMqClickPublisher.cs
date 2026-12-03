using AeroUrl.Application.Abstractions.Messaging;

using RabbitMQ.Client;

namespace AeroUrl.Infrastructure.Messaging
{
    // Publishes click events with publisher confirms. Used by one background service, one event at a time.
    public sealed class RabbitMqClickPublisher : IAsyncDisposable
    {
        private readonly ConnectionFactory _factory;

        private IConnection? _connection;

        private IChannel? _channel;

        public RabbitMqClickPublisher(RabbitMqOptions options)
        {
            _factory = new ConnectionFactory
            {
                Uri = options.ConnectionUri,
                ClientProvidedName = options.ClientName,

                // The background service retries by itself, with its own pause.
                AutomaticRecoveryEnabled = false,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };
        }

        // Returns only after RabbitMQ confirmed the message is stored; throws if it was refused or not routed.
        public async Task PublishAsync(ClickEvent clickEvent, CancellationToken cancellationToken)
        {
            IChannel channel = await GetChannelAsync(cancellationToken);

            BasicProperties properties = new BasicProperties
            {
                // Persistent: the message survives a RabbitMQ restart.
                Persistent = true,
                ContentType = "application/json",
                MessageId = clickEvent.EventId.ToString(),
                Timestamp = new AmqpTimestamp(clickEvent.OccurredAt.ToUnixTimeSeconds())
            };

            // mandatory: a message with no queue to go to comes back as an error instead of vanishing.
            await channel.BasicPublishAsync(
                ClickEventTopology.Exchange,
                ClickEventTopology.RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: ClickEventSerializer.Serialize(clickEvent),
                cancellationToken: cancellationToken);
        }

        // Drops the current connection after a failure; the next publish opens a new one.
        public async Task ResetAsync()
        {
            IChannel? channel = _channel;
            IConnection? connection = _connection;
            _channel = null;
            _connection = null;

            try
            {
                if (channel is not null)
                {
                    await channel.DisposeAsync();
                }

                if (connection is not null)
                {
                    await connection.DisposeAsync();
                }
            }
            catch (Exception)
            {
                // The connection is already broken; there is nothing left to close cleanly.
            }
        }

        public async ValueTask DisposeAsync()
        {
            await ResetAsync();
        }

        private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
        {
            if (_channel is not null && _channel.IsOpen)
            {
                return _channel;
            }

            await ResetAsync();

            _connection = await _factory.CreateConnectionAsync(cancellationToken);

            // Tracking on: BasicPublishAsync waits for the broker's confirmation of each message.
            CreateChannelOptions options = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);

            _channel = await _connection.CreateChannelAsync(options, cancellationToken);

            await ClickEventTopology.DeclareAsync(_channel, cancellationToken);

            return _channel;
        }
    }
}