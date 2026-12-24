using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Annotations;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Annotations;

/// <summary>Handles GET /images/{id}/annotations — lists the annotations of an image.</summary>
public static class ListAnnotationsHandler
{
    public static async Task<Results<Ok<List<AnnotationResponse>>, NotFound<string>>> HandleAsync(
        [FromRoute] int id,
        [FromServices] IImageService images,
        [FromServices] IAnnotationService annotations)
    {
        if (await images.FindByIdAsync(id) is null) return TypedResults.NotFound($"Image {id} not found.");
        return TypedResults.Ok((await annotations.ListByImageAsync(id)).Select(AnnotationMapper.ToResponse).ToList());
    }
}
