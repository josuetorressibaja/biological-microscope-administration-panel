using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Media;

/// <summary>Handles POST /media-token — issues the token that signed-in users append to image URLs.</summary>
public static class CreateMediaTokenHandler
{
    public static Ok<MediaToken> Handle([FromServices] IMediaTokenService tokens) => TypedResults.Ok(tokens.Create());
}
