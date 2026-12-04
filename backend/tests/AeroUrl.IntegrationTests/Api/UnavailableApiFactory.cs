using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AeroUrl.IntegrationTests.Api
{
    // The Api with PostgreSQL and Redis pointing to a closed port, as if both were down.
    public class UnavailableApiFactory : WebApplicationFactory<AeroUrl.Api.Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.UseSetting("ConnectionStrings:Postgres", "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2");
            builder.UseSetting("ConnectionStrings:Redis", "127.0.0.1:1,abortConnect=false,connectTimeout=1000");
            builder.UseSetting("ConnectionStrings:RabbitMq", "amqp://guest:guest@127.0.0.1:1/");
            builder.UseSetting("ShortCode:Alphabet", "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789");
            builder.UseSetting("PublicBaseUrl", ApiFactory.PublicBaseUrl);
            builder.UseSetting("Authentication:Google:ClientId", "test-google-id");
            builder.UseSetting("Authentication:Google:ClientSecret", "test-google-secret");
            builder.UseSetting("Authentication:GitHub:ClientId", "test-github-id");
            builder.UseSetting("Authentication:GitHub:ClientSecret", "test-github-secret");
            builder.UseSetting("DataProtection:Certificate", TestCertificates.DataProtectionPfxBase64);
            builder.UseSetting("DataProtection:CertificatePassword", TestCertificates.Password);
            builder.UseSetting("RateLimit:KeySecret", "test-secret-with-at-least-32-characters!");

            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, TestClientIpStartupFilter>());
        }
    }
}