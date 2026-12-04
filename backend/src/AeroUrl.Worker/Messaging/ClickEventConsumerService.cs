using System.Threading.Channels;

using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Features.UrlAnalytics;
using AeroUrl.Infrastructure.Messaging;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace AeroUrl.Worker.Messaging
{
    // Takes click events from RabbitMQ in batches and counts them (T22).
    // A message is acknowledged only after the database commit, so a crash never loses a click.
    public class ClickEventConsumerService : BackgroundService
    {
        public const ushort MaxBatchSize = 100;

        // After the first message, waits a little for more, so one UPDATE covers many clicks.
        private static readonly TimeSpan BatchWindow = TimeSpan.FromMilliseconds(200);

        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

        private readonly RabbitMqOptions _options;

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<ClickEventConsumerService> _logger;

        public ClickEventConsumerService(
            RabbitMqOptions options,
            IServiceScopeFactory scopeFactory,
            ILogger<ClickEventConsumerService> logger)
        {
            _options = options;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ConsumeAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    // Unacknowledged messages go back to the queue by themselves when the connection closes.
                    _logger.LogWarning(
                        "Click consumer stopped ({ErrorType}); reconnecting in {RetrySeconds} s.",
                        exception.GetType().Name,
                        RetryDelay.TotalSeconds);

                    if (!await WaitAsync(RetryDelay, stoppingToken))
                    {
                        break;
                    }
                }
            }
        }

        private async Task ConsumeAsync(CancellationToken stoppingToken)
        {
            ConnectionFactory factory = new ConnectionFactory
            {
                Uri = _options.ConnectionUri,
                ClientProvidedName = _options.ClientName,

                // This service reconnects by itself, with its own pause.
                AutomaticRecoveryEnabled = false,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };

            await using (IConnection connection = await factory.CreateConnectionAsync(stoppingToken))
            await using (IChannel channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken))
            {
                await ClickEventTopology.DeclareAsync(channel, stoppingToken);

                // Prefetch: RabbitMQ sends at most one batch of unacknowledged messages at a time.
                await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: MaxBatchSize, global: false, stoppingToken);

                // Bounded by the prefetch, so it never grows past one batch.
                Channel<ClickDelivery> deliveries = Channel.CreateUnbounded<ClickDelivery>();

                // When the channel closes (RabbitMQ down), the loop below ends and the service reconnects.
                channel.ChannelShutdownAsync += (sender, args) =>
                {
                    deliveries.Writer.TryComplete();

                    return Task.CompletedTask;
                };

                AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (sender, args) =>
                {
                    // The body buffer is reused by the library after this method returns, so it is copied.
                    deliveries.Writer.TryWrite(new ClickDelivery(args.DeliveryTag, args.Body.ToArray()));

                    return Task.CompletedTask;
                };

                await channel.BasicConsumeAsync(ClickEventTopology.Queue, autoAck: false, consumer, stoppingToken);

                _logger.LogInformation("Consuming click events from {Queue}.", ClickEventTopology.Queue);

                while (await deliveries.Reader.WaitToReadAsync(stoppingToken))
                {
                    List<ClickDelivery> batch = await ReadBatchAsync(deliveries.Reader, stoppingToken);

                    await ProcessBatchAsync(channel, batch, stoppingToken);
                }

                throw new InvalidOperationException("The RabbitMQ channel was closed.");
            }
        }

        private static async Task<List<ClickDelivery>> ReadBatchAsync(ChannelReader<ClickDelivery> reader, CancellationToken stoppingToken)
        {
            List<ClickDelivery> batch = new List<ClickDelivery>();

            ReadAvailable(reader, batch);

            if (batch.Count < MaxBatchSize)
            {
                await Task.Delay(BatchWindow, stoppingToken);
                ReadAvailable(reader, batch);
            }

            return batch;
        }

        private static void ReadAvailable(ChannelReader<ClickDelivery> reader, List<ClickDelivery> batch)
        {
            while (batch.Count < MaxBatchSize && reader.TryRead(out ClickDelivery? delivery))
            {
                batch.Add(delivery);
            }
        }

        private async Task ProcessBatchAsync(IChannel channel, List<ClickDelivery> batch, CancellationToken stoppingToken)
        {
            List<ClickEvent> clickEvents = new List<ClickEvent>();
            ulong lastValidTag = 0;
            int invalidCount = 0;

            foreach (ClickDelivery delivery in batch)
            {
                if (ClickEventSerializer.TryDeserialize(delivery.Body, out ClickEvent? clickEvent))
                {
                    clickEvents.Add(clickEvent!);
                    lastValidTag = Math.Max(lastValidTag, delivery.DeliveryTag);
                }
                else
                {
                    // requeue: false sends it to the dead letter queue; retrying would never fix it.
                    await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, stoppingToken);
                    invalidCount++;
                }
            }

            if (invalidCount > 0)
            {
                _logger.LogWarning("{InvalidCount} invalid click messages were sent to the dead letter queue.", invalidCount);
            }

            if (clickEvents.Count == 0)
            {
                return;
            }

            await RecordUntilSavedAsync(clickEvents, stoppingToken);

            // multiple: true acknowledges every message up to this tag in one go. Older ones were already settled.
            await channel.BasicAckAsync(lastValidTag, multiple: true, stoppingToken);
        }

        // PostgreSQL down: keeps the messages unacknowledged and tries again. Sending them back to the queue
        // would spend their 5 deliveries and move good clicks to the dead letter queue during a short outage.
        private async Task RecordUntilSavedAsync(List<ClickEvent> clickEvents, CancellationToken stoppingToken)
        {
            while (true)
            {
                try
                {
                    using (IServiceScope scope = _scopeFactory.CreateScope())
                    {
                        RecordClicksUseCase useCase = scope.ServiceProvider.GetRequiredService<RecordClicksUseCase>();

                        await useCase.ExecuteAsync(clickEvents, stoppingToken);

                        return;
                    }
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(
                        "Could not save {EventCount} click events ({ErrorType}); retrying in {RetrySeconds} s.",
                        clickEvents.Count,
                        exception.GetType().Name,
                        RetryDelay.TotalSeconds);

                    await Task.Delay(RetryDelay, stoppingToken);
                }
            }
        }

        private static async Task<bool> WaitAsync(TimeSpan delay, CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(delay, stoppingToken);

                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}