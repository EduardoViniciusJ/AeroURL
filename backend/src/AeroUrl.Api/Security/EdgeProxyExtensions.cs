using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace AeroUrl.Api.Security
{
    // Production behind Vercel (T42): Vercel serves the frontend and forwards /api, /signin-* and short codes
    // to this Api with a shared secret header. With the secret configured:
    // - a request without the right secret gets 404, so nobody skips Vercel by calling the server directly;
    // - scheme and host come from PublicBaseUrl, because the browser is on the Vercel domain: the OAuth
    //   redirect_uri must point there, not to the server's own name;
    // - the visitor IP may come from a configured header, read only after the secret matched.
    // Without the secret (local Docker, dotnet run, tests) nothing changes.
    public static class EdgeProxyExtensions
    {
        public const string SecretKey = "EdgeProxy:Secret";

        public const string ClientIpHeaderKey = "EdgeProxy:ClientIpHeader";

        public const string SecretHeaderName = "X-Origin-Secret";

        public const int MinSecretLength = 32;

        // The proxy on the server checks the container directly, without passing through Vercel.
        private const string LivenessPath = "/health/live";

        // Right after the security headers and before the body limit, the login and the rate limit.
        public static IApplicationBuilder UseEdgeProxyGate(this IApplicationBuilder app, IConfiguration configuration, Uri publicBaseUrl)
        {
            string? secret = configuration[SecretKey];

            if (string.IsNullOrEmpty(secret))
            {
                return app;
            }

            if (secret.Length < MinSecretLength)
            {
                throw new InvalidOperationException($"{SecretKey} must have at least {MinSecretLength} characters.");
            }

            byte[] expected = Encoding.UTF8.GetBytes(secret);
            string? clientIpHeader = configuration[ClientIpHeaderKey];
            string scheme = publicBaseUrl.Scheme;
            // Authority leaves out the default port: "https://x/" must stay "x", never "x:443",
            // or the OAuth redirect_uri stops matching the one registered at Google and GitHub.
            HostString host = HostString.FromUriComponent(publicBaseUrl.Authority);

            app.Use(async (context, next) =>
            {
                if (context.Request.Path.Equals(LivenessPath, StringComparison.OrdinalIgnoreCase))
                {
                    await next(context);
                    return;
                }

                if (!HasValidSecret(context.Request, expected))
                {
                    // Same answer as an unknown address: does not reveal that the gate exists.
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                // The secret goes no further: no log, no handler and no outgoing call sees it.
                context.Request.Headers.Remove(SecretHeaderName);
                context.Request.Scheme = scheme;
                context.Request.Host = host;

                if (!string.IsNullOrEmpty(clientIpHeader))
                {
                    IPAddress? clientIp = ReadClientIp(context.Request, clientIpHeader);

                    // Missing or invalid: keeps the connection IP. Everyone then shares one limit, which fails closed.
                    if (clientIp is not null)
                    {
                        context.Connection.RemoteIpAddress = clientIp;
                    }
                }

                await next(context);
            });

            return app;
        }

        private static bool HasValidSecret(HttpRequest request, byte[] expected)
        {
            string? received = request.Headers[SecretHeaderName];

            if (string.IsNullOrEmpty(received))
            {
                return false;
            }

            // Constant time: the answer time does not tell how many characters were right.
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(received), expected);
        }

        // Vercel overwrites any X-Forwarded-For sent by the visitor, so the first value is the visitor.
        // Proxies after Vercel only append to the right.
        private static IPAddress? ReadClientIp(HttpRequest request, string headerName)
        {
            string? value = request.Headers[headerName];

            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            string first = value.Split(',')[0].Trim();

            return IPAddress.TryParse(first, out IPAddress? address) ? address : null;
        }
    }
}