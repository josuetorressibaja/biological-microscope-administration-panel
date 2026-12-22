using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Annotations;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Annotations;

/// <summary>Handles PUT /images/{id}/annotations — replaces all the annotations of an image.</summary>
public static class ReplaceAnnotationsHandler
{
    public static async Task<Results<Ok<List<AnnotationResponse>>, BadRequest<ErrorResponse>, NotFound<string>>> HandleAsync(
        [FromRoute] int id,
        [FromBody] ReplaceAnnotationsRequest request,
        [FromServices] IImageService images,
        [FromServices] IAnnotationService annotations)
    {
        if (await images.FindByIdAsync(id) is null) return TypedResults.NotFound($"Image {id} not found.");
        try
        {
            var saved = await annotations.ReplaceAsync(id, AnnotationMapper.ToEntities(id, request));
            return TypedResults.Ok(saved.Select(AnnotationMapper.ToResponse).ToList());
        }
        catch (ValidationException ex)
        {
            return TypedResults.BadRequest(new ErrorResponse(ex.Errors));
        }
    }
}
