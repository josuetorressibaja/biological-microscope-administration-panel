using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

/// <summary>Handles POST /auth/demo-login — signs in as the read-only demo account, if one is configured.</summary>
public static class DemoLoginHandler
{
    public static async Task<Results<Ok<LoginResponse>, NotFound>> HandleAsync([FromServices] IAuthService service)
    {
        var result = await service.LoginAsDemoViewerAsync();
        if (result is null) return TypedResults.NotFound();
        return TypedResults.Ok(new LoginResponse(result.AccessToken, result.ExpiresAtUtc, result.Email, result.Roles));
    }
}
