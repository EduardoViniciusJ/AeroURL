using AeroUrl.Application.Features.Authentication;
using AeroUrl.Application.Features.UrlAnalytics;
using AeroUrl.Application.Features.UrlManagement;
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
            services.AddScoped<SignInExternalUserUseCase>();
            services.AddScoped<GetLinkStatsUseCase>();
            services.AddScoped<ListMyLinksUseCase>();
            services.AddScoped<DeleteLinkUseCase>();

            return services;
        }

        // Use cases of the Worker: it only counts clicks, so it does not need the shortening options.
        public static IServiceCollection AddClickAnalytics(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);

            services.AddScoped<RecordClicksUseCase>();
            services.AddScoped<PurgeProcessedClicksUseCase>();

            return services;
        }
    }
}