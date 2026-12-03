using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace AeroUrl.IntegrationTests.Api
{
    // Tests only: the in-memory server has no client IP, so the test chooses one.
    // With the header, the request uses that IP; without it, each request gets a random IP.
    public class TestClientIpStartupFilter : IStartupFilter
    {
        public const string HeaderName = "X-Test-Client-Ip";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    string? ip = context.Request.Headers[HeaderName];

                    context.Connection.RemoteIpAddress = ip is not null
                        ? IPAddress.Parse(ip)
                        : new IPAddress(Random.Shared.NextInt64(0x01000000, 0xDFFFFFFF));

                    await nextMiddleware(context);
                });

                next(app);
            };
        }
    }
}