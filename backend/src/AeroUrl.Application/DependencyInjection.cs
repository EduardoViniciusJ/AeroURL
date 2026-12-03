using AeroUrl.Application.Features.UrlRedirect;
using AeroUrl.Application.Features.UrlShortening;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AeroUrl.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, ShortenUrlOptions shortenUrlOptions)
        {
            services.AddSingleton(shortenUrlOptions);

            // Singleton: the system clock has no state. TryAdd lets tests replace it.
            services.TryAddSingleton(TimeProvider.System);

            // Scoped: the use case depends on the repository, which is Scoped.
            services.AddScoped<ShortenUrlUseCase>();
            services.AddScoped<SyncIdCounterUseCase>();
            services.AddScoped<ResolveShortUrlUseCase>();

            return services;
        }
    }
}