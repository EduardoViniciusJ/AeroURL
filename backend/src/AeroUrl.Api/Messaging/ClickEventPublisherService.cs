using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Infrastructure.Messaging;

namespace AeroUrl.Api.Messaging
{
    // Runs in the background of the Api: takes click events from memory and publishes them to RabbitMQ (T22).
    public class ClickEventPublisherService : BackgroundService
    {
        public const int MaxBatchSize = 100;

        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

        private readonly ClickEventChannel _queue;

        private readonly RabbitMqClickPublisher _publisher;

        private readonly ILogger<ClickEventPublisherService> _logger;

        public ClickEventPublisherService(
            ClickEventChannel queue,
            RabbitMqClickPublisher publisher,
            ILogger<ClickEventPublisherService> logger)
        {
            _queue = queue;
            _publisher = publisher;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Events taken from memory but not confirmed yet. They are retried, never thrown away.
            List<ClickEvent> pending = new List<ClickEvent>();

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (pending.Count == 0 && !await _queue.Reader.WaitToReadAsync(stoppingToken))
                    {
                        break;
                    }

                    while (pending.Count < MaxBatchSize && _queue.Reader.TryRead(out ClickEvent? clickEvent))
                    {
                        pending.Add(clickEvent);
                    }

                    await PublishAsync(pending, stoppingToken);
                    LogDroppedEvents();
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    // Only the error type and the count: no short code in the log.
                    _logger.LogWarning(
                        "Could not publish click events ({ErrorType}); {PendingCount} waiting. Retrying in {RetrySeconds} s.",
                        exception.GetType().Name,
                        pending.Count,
                        RetryDelay.TotalSeconds);

                    await _publisher.ResetAsync();

                    if (!await WaitBeforeRetryAsync(stoppingToken))
                    {
                        break;
                    }
                }
            }

            await _publisher.DisposeAsync();
        }

        // Removes each event only after RabbitMQ confirmed it, so a failure keeps the rest for the retry.
        private async Task PublishAsync(List<ClickEvent> pending, CancellationToken stoppingToken)
        {
            int published = 0;

            try
            {
                foreach (ClickEvent clickEvent in pending)
                {
                    await _publisher.PublishAsync(clickEvent, stoppingToken);
                    published++;
                }
            }
            finally
            {
                pending.RemoveRange(0, published);
            }
        }

        private void LogDroppedEvents()
        {
            long dropped = _queue.TakeDroppedCount();

            if (dropped > 0)
            {
                _logger.LogWarning("{DroppedCount} click events were dropped because the in-memory queue was full.", dropped);
            }
        }

        private static async Task<bool> WaitBeforeRetryAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(RetryDelay, stoppingToken);

                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}