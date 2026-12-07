using AeroUrl.Api.Security;

using Microsoft.AspNetCore.Hosting;

namespace AeroUrl.IntegrationTests.Api
{
    // The Api as it runs behind Vercel (T42): only requests with the shared secret are accepted.
    public class EdgeProxyApiFactory : ApiFactory
    {
        public const string Secret = "test-edge-secret-with-at-least-32-characters";

        public const string ClientIpHeader = "X-Forwarded-For";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.UseSetting(EdgeProxyExtensions.SecretKey, Secret);
            builder.UseSetting(EdgeProxyExtensions.ClientIpHeaderKey, ClientIpHeader);
        }
    }
}