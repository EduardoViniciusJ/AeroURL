using AeroUrl.Application.Features.UrlShortening;

namespace AeroUrl.Api.Startup
{
    // Runs recovery A once, before the Api starts answering requests.
    public static class IdCounterStartup
    {
        public static async Task RunAsync(IServiceProvider services)
        {
            // The repository and the DbContext are Scoped, so a scope is needed outside a request.
            await using AsyncServiceScope scope = services.CreateAsyncScope();

            ILogger logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(IdCounterStartup).FullName!);

            SyncIdCounterUseCase useCase = scope.ServiceProvider.GetRequiredService<SyncIdCounterUseCase>();

            try
            {
                await useCase.ExecuteAsync();

                logger.LogInformation("Id counter synchronized with the database.");
            }
            catch (Exception exception)
            {
                // The Api still starts: redirects keep working, and recovery B fixes the counter on the first collision.
                logger.LogWarning(exception, "Could not synchronize the id counter at startup.");
            }
        }
    }
}