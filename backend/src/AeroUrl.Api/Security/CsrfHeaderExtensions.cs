using Microsoft.AspNetCore.Mvc;

namespace AeroUrl.Api.Security
{
    // Second guard against CSRF, beyond the SameSite=Lax cookie (T35).
    // A request that changes data AND carries a session must send "X-Requested-With: XMLHttpRequest".
    // A form on another site cannot send custom headers, and a fetch from another site with one
    // needs a CORS preflight, which this API never allows.
    public static class CsrfHeaderExtensions
    {
        public const string HeaderName = "X-Requested-With";

        public const string HeaderValue = "XMLHttpRequest";

        // Runs after UseAuthentication: without a session there is nothing for an attacker to borrow.
        public static IApplicationBuilder UseCsrfHeaderCheck(this IApplicationBuilder app)
        {
            app.Use(async (context, next) =>
            {
                if (ChangesData(context.Request.Method)
                    && context.User.Identity?.IsAuthenticated == true
                    && !HasHeader(context.Request))
                {
                    await WriteForbiddenAsync(context);
                    return;
                }

                await next(context);
            });

            return app;
        }

        // GET, HEAD and OPTIONS must never change data, so they need no header.
        private static bool ChangesData(string method)
        {
            return HttpMethods.IsPost(method)
                || HttpMethods.IsPut(method)
                || HttpMethods.IsPatch(method)
                || HttpMethods.IsDelete(method);
        }

        private static bool HasHeader(HttpRequest request)
        {
            return string.Equals(request.Headers[HeaderName].ToString(), HeaderValue, StringComparison.OrdinalIgnoreCase);
        }

        // Fixed text: the request is never echoed back.
        private static async Task WriteForbiddenAsync(HttpContext context)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            IProblemDetailsService problemDetails = context.RequestServices.GetRequiredService<IProblemDetailsService>();

            await problemDetails.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Forbidden",
                    Detail = "This request is missing a required header."
                }
            });
        }
    }
}