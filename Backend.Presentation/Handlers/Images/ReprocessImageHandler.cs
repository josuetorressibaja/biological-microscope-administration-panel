using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Images;

/// <summary>Handles POST /images/{id}/reprocess — queues a failed image for processing again.</summary>
public static class ReprocessImageHandler
{
    public static async Task<Results<Accepted, NotFound<string>, Conflict<string>>> HandleAsync(
        [FromRoute] int id,
        [FromServices] IImageService service)
    {
        if (await service.ReprocessAsync(id)) return TypedResults.Accepted((string?)null);

        return await service.FindByIdAsync(id) is null
            ? TypedResults.NotFound($"Image {id} not found.")
            : TypedResults.Conflict("Only images that failed can be processed again.");
    }
}
