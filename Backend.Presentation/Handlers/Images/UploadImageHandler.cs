using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Images;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Images;

/// <summary>Handles POST /slides/{id}/images — stores an image and queues it for processing.</summary>
public static class UploadImageHandler
{
    public static async Task<Results<Created<ImageResponse>, BadRequest<ErrorResponse>, NotFound<string>>> HandleAsync(
        [FromRoute] int id,
        IFormFile file,
        [FromForm] int order,
        [FromServices] ISlideService slideService,
        [FromServices] IImageService imageService,
        [FromServices] IFileStorageService fileStorageService,
        [FromForm] int? objective = null,
        [FromForm] decimal? micronsPerPixel = null)
    {
        var errors = new List<ValidationError>();

        var slide = await slideService.FindByIdAsync(id);
        if (slide is null) return TypedResults.NotFound($"Slide {id} not found.");

        if (file is null || file.Length == 0)
            errors.Add(new("File", "A non-empty file is required."));

        if (!ImageOrder.TryCreate(order, out var imageOrder))
            errors.Add(new("Order", $"Order must be between {ImageOrder.Min} and {ImageOrder.Max}."));

        var calibration = ImageMapper.ParseCalibration(objective, micronsPerPixel, errors);

        ImageFileName? fileName = null;
        if (file is not null && file.Length > 0 && !ImageFileName.TryCreate(file.FileName, out fileName))
            errors.Add(new("File", $"File name must be 1 to {ImageFileName.MaxLength} characters long."));

        if (errors.Count > 0) return TypedResults.BadRequest(new ErrorResponse(errors));

        await using var content = file!.OpenReadStream();
        var fileUrl = await fileStorageService.SaveAsync(content, file.FileName);

        if (!ImageUrl.TryCreate(fileUrl, out var url))
            return TypedResults.BadRequest(new ErrorResponse([new("File", "Generated file URL is invalid.")]));

        var image = new Image(url!, fileName!, imageOrder!, id)
        {
            Objective = calibration.Objective,
            MicronsPerPixel = calibration.MicronsPerPixel,
        };
        try
        {
            var created = await imageService.CreateAsync(image);
            return TypedResults.Created($"/api/slides/{id}/images", ImageMapper.ToResponse(created));
        }
        catch
        {
            // Without a record nothing would ever delete the file (e.g. the slide was just deleted).
            await fileStorageService.DeleteAsync(fileUrl);
            throw;
        }
    }
}
