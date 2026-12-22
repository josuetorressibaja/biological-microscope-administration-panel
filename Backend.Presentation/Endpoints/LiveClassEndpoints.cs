using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.LiveClasses;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

/// <summary>Maps the live class endpoints. The class itself runs over <see cref="Hubs.LiveClassHub"/>.</summary>
public static class LiveClassEndpoints
{
    public static IEndpointRouteBuilder MapLiveClassEndpoints(this IEndpointRouteBuilder builder)
    {
        // Any signed-in user: a class shows only public slides and changes nothing in the collection.
        builder.MapPost("/classes", StartClassHandler.HandleAsync);
        return builder;
    }
}
