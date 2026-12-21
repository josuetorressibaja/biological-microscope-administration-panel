using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

/// <summary>Maps the login and current-user endpoints.</summary>
public static class AuthEndpoints
{
    public const string LoginRateLimitPolicy = "login";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapPost("/auth/login", LoginHandler.HandleAsync)
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimitPolicy);
        builder.MapPost("/auth/demo-login", DemoLoginHandler.HandleAsync)
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimitPolicy);
        builder.MapGet("/auth/options", GetAuthOptionsHandler.Handle)
            .AllowAnonymous();
        builder.MapGet("/auth/me", GetCurrentUserHandler.Handle)
            .RequireAuthorization(AuthPolicies.CanRead);
        return builder;
    }
}
