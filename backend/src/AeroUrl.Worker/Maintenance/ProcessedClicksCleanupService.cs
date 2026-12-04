using AeroUrl.Application.Features.UrlAnalytics;

namespace AeroUrl.Worker.Maintenance
{
    // Keeps processed_click_events small: once an hour deletes ids older than 7 days (T22).
    public class ProcessedClicksCleanupService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<ProcessedClicksCleanupService> _logger;

        public ProcessedClicksCleanupService(IServiceScopeFactory scopeFactory, ILogger<ProcessedClicksCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using (PeriodicTimer timer = new PeriodicTimer(Interval))
            {
                try
                {
                    // Runs once at startup and then every hour.
                    do
                    {
                        await CleanAsync(stoppingToken);
                    }
                    while (await timer.WaitForNextTickAsync(stoppingToken));
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // The Worker is stopping.
                }
            }
        }

        private async Task CleanAsync(CancellationToken stoppingToken)
        {
            try
            {
                using (IServiceScope scope = _scopeFactory.CreateScope())
                {
                    PurgeProcessedClicksUseCase useCase = scope.ServiceProvider.GetRequiredService<PurgeProcessedClicksUseCase>();

                    int deleted = await useCase.ExecuteAsync(stoppingToken);

                    _logger.LogInformation("Deleted {DeletedCount} processed click events older than 7 days.", deleted);
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A failure here only delays the cleanup; the next hour tries again.
                _logger.LogWarning("Cleanup of processed click events failed ({ErrorType}).", exception.GetType().Name);
            }
        }
    }
}