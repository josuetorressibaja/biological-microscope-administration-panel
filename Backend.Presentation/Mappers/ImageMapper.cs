using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Images;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

/// <summary>Maps between <see cref="Image"/> entities and their DTOs.</summary>
public static class ImageMapper
{
    /// <summary>Converts an <see cref="Image"/> entity to an <see cref="ImageResponse"/>.</summary>
    public static ImageResponse ToResponse(Image image) =>
        new(image.Id, MediaRoutes.UrlOf(image.Id, MediaRoutes.Original), image.FileName.Value,
            image.Order.Value, image.UploadedAt, image.SlideId,
            image.Objective?.Value, image.MicronsPerPixel?.Value,
            image.Status.ToString(), image.ProcessingError?.ToString(),
            image.Status == ImageStatus.Ready ? MediaRoutes.UrlOf(image.Id, MediaRoutes.Thumbnail) : null,
            image.Width, image.Height);

    /// <summary>
    /// Validates the optional objective and calibration of an image, adding any problem to
    /// <paramref name="errors"/>. Null means "unknown" and is valid.
    /// </summary>
    public static (Objective? Objective, MicronsPerPixel? MicronsPerPixel) ParseCalibration(
        int? objective, decimal? micronsPerPixel, List<ValidationError> errors)
    {
        Objective? parsedObjective = null;
        if (objective is not null && !Objective.TryCreate(objective.Value, out parsedObjective))
            errors.Add(new("Objective", $"Must be one of: {string.Join(", ", Objective.Allowed)}."));

        MicronsPerPixel? parsedMicrons = null;
        if (micronsPerPixel is not null && !MicronsPerPixel.TryCreate(micronsPerPixel.Value, out parsedMicrons))
            errors.Add(new("MicronsPerPixel", FormattableString.Invariant(
                $"Must be between {MicronsPerPixel.Min} and {MicronsPerPixel.Max}.")));

        return (parsedObjective, parsedMicrons);
    }

    /// <summary>Applies an updated order to an existing <see cref="Image"/> entity.</summary>
    public static void ApplyOrderUpdate(Image image, int order)
    {
        if (!ImageOrder.TryCreate(order, out var imageOrder))
            throw new ValidationException($"Order must be between {ImageOrder.Min} and {ImageOrder.Max}.");

        image.Order = imageOrder!;
    }
}
