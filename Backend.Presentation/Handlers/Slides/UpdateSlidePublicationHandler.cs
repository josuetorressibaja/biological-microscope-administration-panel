using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Slides;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Slides;

/// <summary>Handles PUT /slides/{id}/publication — publishes a slide to the virtual microscope or takes it down.</summary>
public static class UpdateSlidePublicationHandler
{
    public static async Task<Results<Ok<SlideResponse>, NotFound<string>>> HandleAsync(
        [FromRoute] int id,
        [FromBody] UpdateSlidePublicationRequest request,
        [FromServices] ISlideService service)
    {
        var existing = await service.FindByIdAsync(id);
        if (existing is null) return TypedResults.NotFound($"Slide {id} not found.");

        existing.IsPublished = request.IsPublished;
        var result = await service.UpdateAsync(existing);
        return TypedResults.Ok(SlideMapper.ToResponse(result));
    }
}
