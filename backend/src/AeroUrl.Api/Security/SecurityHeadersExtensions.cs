namespace AeroUrl.Api.Security
{
    public static class SecurityHeadersExtensions
    {
        // Headers sent on every response. The Api only returns JSON and redirects.
        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        {
            app.Use(async (context, next) =>
            {
                // The browser must not guess another content type (e.g. treat JSON as HTML).
                context.Response.Headers.XContentTypeOptions = "nosniff";

                // No referrer is sent to the destination of a redirect.
                context.Response.Headers["Referrer-Policy"] = "no-referrer";

                // Nothing the Api answers may be kept by a cache in between (Vercel's CDN in production, T42):
                // a cached answer would show one user's links to another, or keep a deleted link working.
                // Set when the response starts, so an endpoint that chose its own value keeps it.
                context.Response.OnStarting(() =>
                {
                    if (!context.Response.Headers.ContainsKey("Cache-Control"))
                    {
                        context.Response.Headers.CacheControl = "no-store";
                    }

                    return Task.CompletedTask;
                });

                await next(context);
            });

            return app;
        }
    }
}