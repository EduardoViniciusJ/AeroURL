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

                await next(context);
            });

            return app;
        }
    }
}