using Microsoft.AspNetCore.HttpOverrides;

namespace AeroUrl.Api.Security
{
    // Behind Traefik the HTTPS ends at the proxy (T26): the client IP and the "https" scheme arrive in
    // X-Forwarded-For and X-Forwarded-Proto. They are trusted only when the request comes from a configured
    // proxy network. With no network configured, the headers are never read.
    public static class ForwardedHeadersSetup
    {
        public const string KnownNetworksKey = "ForwardedHeaders:KnownNetworks";

        public static IServiceCollection AddAeroUrlForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
        {
            List<System.Net.IPNetwork> networks = ReadKnownNetworks(configuration);

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                // Only the client IP and the scheme. X-Forwarded-Host is ignored: links come from PublicBaseUrl.
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

                // Only the last hop, the one the proxy wrote. Values further left were sent by the client.
                options.ForwardLimit = 1;

                // The defaults trust loopback; here only the configured proxy networks are trusted.
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();

                foreach (System.Net.IPNetwork network in networks)
                {
                    options.KnownIPNetworks.Add(network);
                }
            });

            return services;
        }

        // Must be the first middleware: the rate limit and the login read the corrected IP and scheme.
        public static IApplicationBuilder UseAeroUrlForwardedHeaders(this IApplicationBuilder app, IConfiguration configuration)
        {
            // With empty lists the ASP.NET middleware would trust ANY sender, so it is not added at all.
            if (ReadKnownNetworks(configuration).Count == 0)
            {
                return app;
            }

            return app.UseForwardedHeaders();
        }

        private static List<System.Net.IPNetwork> ReadKnownNetworks(IConfiguration configuration)
        {
            List<System.Net.IPNetwork> networks = new List<System.Net.IPNetwork>();

            foreach (IConfigurationSection section in configuration.GetSection(KnownNetworksKey).GetChildren())
            {
                if (!System.Net.IPNetwork.TryParse(section.Value, out System.Net.IPNetwork network))
                {
                    throw new InvalidOperationException(
                        $"{KnownNetworksKey} has an invalid entry. Use CIDR notation, for example 172.29.0.10/32.");
                }

                networks.Add(network);
            }

            return networks;
        }
    }
}