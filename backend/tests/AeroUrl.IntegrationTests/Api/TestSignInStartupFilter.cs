using AeroUrl.Api.Features.Authentication;
using AeroUrl.Application.Features.Authentication;
using AeroUrl.Domain.Entities;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AeroUrl.IntegrationTests.Api
{
    // Tests only: replaces the trip to Google/GitHub. "POST /test/sign-in?provider=github&id=123&name=Ana"
    // runs the real use case and writes the real session cookie, as the provider callback would.
    public class TestSignInStartupFilter : IStartupFilter
    {
        public const string Path = "/test/sign-in";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    if (!HttpMethods.IsPost(context.Request.Method) || context.Request.Path != Path)
                    {
                        await nextMiddleware(context);

                        return;
                    }

                    LoginProvider provider = Enum.Parse<LoginProvider>(context.Request.Query["provider"].ToString(), true);
                    string providerUserId = context.Request.Query["id"].ToString();
                    string? displayName = context.Request.Query["name"];

                    SignInExternalUserUseCase useCase = context.RequestServices.GetRequiredService<SignInExternalUserUseCase>();
                    User user = await useCase.ExecuteAsync(provider, providerUserId, displayName);

                    await context.SignInAsync(
                        AuthenticationSetup.CookieScheme,
                        AuthClaims.CreatePrincipal(user, provider, AuthenticationSetup.CookieScheme));

                    context.Response.StatusCode = StatusCodes.Status204NoContent;
                });

                next(app);
            };
        }
    }
}