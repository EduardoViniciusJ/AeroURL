using Microsoft.AspNetCore.Http.Features;

namespace AeroUrl.Api.Security
{
    public static class RequestBodyLimitExtensions
    {
        // The Api only receives small JSON bodies, so a large body is refused before it is read.
        public static IApplicationBuilder UseRequestBodyLimit(this IApplicationBuilder app, long maxBytes)
        {
            app.Use(async (context, next) =>
            {
                // Body with a declared size: refused right away, without reading it.
                if (context.Request.ContentLength > maxBytes)
                {
                    context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    return;
                }

                // Body without a declared size (chunked): the server stops reading past the limit.
                IHttpMaxRequestBodySizeFeature? feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

                if (feature is not null && !feature.IsReadOnly)
                {
                    feature.MaxRequestBodySize = maxBytes;
                }

                await next(context);
            });

            return app;
        }
    }
}