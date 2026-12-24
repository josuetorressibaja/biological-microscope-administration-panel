using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Groups;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

/// <summary>Maps all endpoints related to biological groups.</summary>
public static class GroupEndpoints
{
    public static IEndpointRouteBuilder MapGroupEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapPost("/groups", CreateGroupHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapGet("/groups", ListGroupsHandler.HandleAsync);
        builder.MapGet("/groups/{id}", GetGroupHandler.HandleAsync);
        builder.MapPut("/groups/{id}", UpdateGroupHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapDelete("/groups/{id}", DeleteGroupHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        return builder;
    }
}
