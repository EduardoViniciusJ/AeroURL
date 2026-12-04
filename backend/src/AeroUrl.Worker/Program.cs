using AeroUrl.Application;
using AeroUrl.Infrastructure;
using AeroUrl.Worker.Maintenance;
using AeroUrl.Worker.Messaging;

namespace AeroUrl.Worker
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            IHost host = CreateHost(args);

            await host.RunAsync();
        }

        // Public so the integration tests start the real Worker, passing their settings as arguments.
        public static IHost CreateHost(string[] args)
        {
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

            builder.Services.AddClickAnalytics();
            builder.Services.AddClickProcessing(builder.Configuration);

            // Reads click events from RabbitMQ and adds them to the links (T22).
            builder.Services.AddHostedService<ClickEventConsumerService>();

            // Deletes processed event ids older than 7 days, once an hour.
            builder.Services.AddHostedService<ProcessedClicksCleanupService>();

            return builder.Build();
        }
    }
}