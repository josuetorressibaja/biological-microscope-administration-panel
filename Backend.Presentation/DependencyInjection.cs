using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation;

/// <summary>Provides extension methods for configuring dependency injection in the presentation layer.</summary>
public static class DependencyInjection
{
    /// <summary>Registers presentation layer services into the dependency injection container.</summary>
    public static IServiceCollection AddPresentationLayerServices(this IServiceCollection services)
    {
        return services;
    }

    /// <summary>Maps all presentation layer endpoints.</summary>
    public static IEndpointRouteBuilder MapPresentationLayerEndpoints(this IEndpointRouteBuilder builder)
    {
        // Toda la API vive bajo /api para no chocar con las rutas de la SPA
        // (/groups, /slides/{id}, ...) cuando ambas se sirven desde el mismo origen.
        var api = builder.MapGroup("/api");
        api.MapGroupEndpoints();
        api.MapBoxEndpoints();
        api.MapSlideEndpoints();
        api.MapImageEndpoints();
        return builder;
    }
}
