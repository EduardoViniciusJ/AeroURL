using AeroUrl.Api.Startup;
using AeroUrl.Application;
using AeroUrl.Infrastructure;

namespace AeroUrl.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);

            WebApplication app = builder.Build();

            // Recovery A: the counter is fixed before the first request.
            await IdCounterStartup.RunAsync(app.Services);

            app.MapGet("/", () => "AeroURL is running");

            await app.RunAsync();
        }
    }
}