using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Images;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Images;

/// <summary>Handles PUT /images/{id}/calibration — sets an image's objective and micrometers per pixel.</summary>
public static class UpdateImageCalibrationHandler
{
    public static async Task<Results<Ok<ImageResponse>, BadRequest<ErrorResponse>, NotFound<string>>> HandleAsync(
        [FromRoute] int id,
        [FromBody] UpdateImageCalibrationRequest request,
        [FromServices] IImageService service)
    {
        var existing = await service.FindByIdAsync(id);
        if (existing is null) return TypedResults.NotFound($"Image {id} not found.");

        var errors = new List<ValidationError>();
        var calibration = ImageMapper.ParseCalibration(request.Objective, request.MicronsPerPixel, errors);
        if (errors.Count > 0) return TypedResults.BadRequest(new ErrorResponse(errors));

        existing.Objective = calibration.Objective;
        existing.MicronsPerPixel = calibration.MicronsPerPixel;
        var result = await service.UpdateAsync(existing);
        return TypedResults.Ok(ImageMapper.ToResponse(result));
    }
}
