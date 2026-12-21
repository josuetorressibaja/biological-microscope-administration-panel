using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

/// <summary>Handles GET /auth/options — tells the login page which sign-in options are available.</summary>
public static class GetAuthOptionsHandler
{
    public static Ok<AuthOptionsResponse> Handle([FromServices] IAuthService service) =>
        TypedResults.Ok(new AuthOptionsResponse(service.IsDemoLoginEnabled));
}
