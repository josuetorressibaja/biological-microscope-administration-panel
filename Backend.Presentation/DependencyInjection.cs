using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Caching;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Usage;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Hubs;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Processing;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation;

/// <summary>Provides extension methods for configuring dependency injection in the presentation layer.</summary>
public static class DependencyInjection
{
    /// <summary>Registers presentation layer services into the dependency injection container.</summary>
    public static IServiceCollection AddPresentationLayerServices(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddAuthorization(AuthPolicies.Configure);
        services.AddOutputCache(PublicCollectionCache.Configure);
        services.AddSingleton<IPublicCollectionCache, PublicCollectionCache>();

        // Slows down password guessing: by default at most 10 login attempts per minute per
        // client IP (Auth:LoginAttemptsPerMinute).
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthEndpoints.LoginRateLimitPolicy, context =>
            {
                var limit = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("Auth:LoginAttemptsPerMinute", 10);
                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
            });
        });
        return services;
    }

    /// <summary>Maps all presentation layer endpoints.</summary>
    public static IEndpointRouteBuilder MapPresentationLayerEndpoints(this IEndpointRouteBuilder builder)
    {
        // Toda la API vive bajo /api para no chocar con las rutas de la SPA
        // (/groups, /slides/{id}, ...) cuando ambas se sirven desde el mismo origen.
        // Por defecto todo requiere sesión; cada endpoint de escritura exige además rol Admin.
        var api = builder.MapGroup("/api").RequireAuthorization(AuthPolicies.CanRead);
        api.MapAuthEndpoints();
        api.MapLiveClassEndpoints();
        api.MapGet("/usage", GetUsageHandler.HandleAsync);

        // Cualquier escritura en el catálogo invalida la caché de la API pública y despierta al
        // worker de imágenes (hay algo que procesar o archivos que borrar).
        var catalog = api.MapGroup("")
            .AddEndpointFilter<InvalidatePublicCollectionFilter>()
            .AddEndpointFilter<WakeImageWorkerFilter>();
        catalog.MapGroupEndpoints();
        catalog.MapBoxEndpoints();
        catalog.MapSlideEndpoints();
        catalog.MapImageEndpoints();

        // Lo que consume el microscopio virtual: anónimo y solo láminas publicadas.
        builder.MapGroup("/api/public").AllowAnonymous().MapPublicEndpoints();
        builder.MapMediaEndpoints();
        builder.MapHub<LiveClassHub>(LiveClassHub.Path);
        return builder;
    }
}
