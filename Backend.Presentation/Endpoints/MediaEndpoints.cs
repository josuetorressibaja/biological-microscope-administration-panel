using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Media;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

/// <summary>Maps the endpoints that serve image files.</summary>
public static class MediaEndpoints
{
    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(MediaRoutes.Pattern, GetMediaHandler.HandleAsync).AllowAnonymous();
        builder.MapPost("/api/media-token", CreateMediaTokenHandler.Handle)
            .RequireAuthorization(AuthPolicies.CanRead);

        // The local storage folder is inside wwwroot. A matched endpoint wins over the static files
        // middleware, so this keeps drafts from being downloaded by their file path.
        builder.Map("/uploads/{**path}", () => Results.NotFound()).ExcludeFromDescription();
        return builder;
    }
}
