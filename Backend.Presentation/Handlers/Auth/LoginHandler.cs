using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

/// <summary>Handles POST /auth/login — exchanges email and password for a bearer token.</summary>
public static class LoginHandler
{
    public static async Task<Results<Ok<LoginResponse>, BadRequest<ErrorResponse>, UnauthorizedHttpResult>> HandleAsync(
        [FromBody] LoginRequest request,
        [FromServices] IAuthService service)
    {
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(request.Email)) errors.Add(new ValidationError("Email", "Email is required."));
        if (string.IsNullOrWhiteSpace(request.Password)) errors.Add(new ValidationError("Password", "Password is required."));
        if (errors.Count > 0) return TypedResults.BadRequest(new ErrorResponse(errors));

        var result = await service.LoginAsync(request.Email.Trim(), request.Password);
        if (result is null) return TypedResults.Unauthorized();

        return TypedResults.Ok(new LoginResponse(result.AccessToken, result.ExpiresAtUtc, result.Email, result.Roles));
    }
}
