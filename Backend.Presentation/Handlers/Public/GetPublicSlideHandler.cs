using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Public;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Public;

/// <summary>
/// Handles GET /public/slides/{id} — returns a published slide with its images. An unpublished
/// slide gets the same 404 as a missing one, so drafts can't be discovered.
/// </summary>
public static class GetPublicSlideHandler
{
    public static async Task<Results<Ok<PublicSlideResponse>, NotFound<string>>> HandleAsync(
        [FromRoute] int id,
        [FromServices] ISlideService service)
    {
        var slide = await service.FindPublishedByIdAsync(id);
        return slide is null
            ? TypedResults.NotFound($"Slide {id} not found.")
            : TypedResults.Ok(PublicCollectionMapper.ToSlide(slide));
    }
}
