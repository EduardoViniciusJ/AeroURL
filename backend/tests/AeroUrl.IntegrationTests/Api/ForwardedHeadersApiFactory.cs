using Microsoft.AspNetCore.Hosting;

namespace AeroUrl.IntegrationTests.Api
{
    // The Api as it runs behind Traefik: forwarded headers are trusted only from the proxy network.
    public class ForwardedHeadersApiFactory : ApiFactory
    {
        public const string ProxyNetwork = "10.20.0.0/16";

        public const string ProxyIp = "10.20.0.5";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.UseSetting("ForwardedHeaders:KnownNetworks:0", ProxyNetwork);
        }
    }
}