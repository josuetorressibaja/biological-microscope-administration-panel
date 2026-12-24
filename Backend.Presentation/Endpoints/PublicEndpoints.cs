using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Caching;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Public;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Usage;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

/// <summary>Maps the anonymous endpoints used by the virtual microscope.</summary>
public static class PublicEndpoints
{
    public static IEndpointRouteBuilder MapPublicEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapGet("/collection", GetPublicCollectionHandler.HandleAsync)
            .CacheOutput(PublicCollectionCache.Policy);
        builder.MapGet("/slides/{id}", GetPublicSlideHandler.HandleAsync)
            .CacheOutput(PublicCollectionCache.Policy);
        builder.MapPost("/usage", RecordImageOpenedHandler.HandleAsync);
        return builder;
    }
}
