using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

/// <summary>Handles GET /auth/me — returns the email and roles of the bearer token's owner.</summary>
public static class GetCurrentUserHandler
{
    public static Ok<CurrentUserResponse> Handle(ClaimsPrincipal user)
    {
        var identity = user.Identity as ClaimsIdentity;
        var roleType = identity?.RoleClaimType ?? ClaimTypes.Role;
        var roles = user.FindAll(roleType).Select(c => c.Value).ToList();
        return TypedResults.Ok(new CurrentUserResponse(user.Identity?.Name ?? "", roles));
    }
}
