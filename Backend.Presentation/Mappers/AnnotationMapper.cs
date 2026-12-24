using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Annotations;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

/// <summary>Maps between <see cref="Annotation"/> entities and their DTOs.</summary>
public static class AnnotationMapper
{
    public static AnnotationResponse ToResponse(Annotation a) =>
        new(a.Id, a.Label.Value, a.Description?.Value, a.X, a.Y, a.Radius);

    /// <summary>Validates every annotation of a request and numbers them in the order given.</summary>
    /// <exception cref="ValidationException">With the problems of all of them.</exception>
    public static List<Annotation> ToEntities(int imageId, ReplaceAnnotationsRequest request)
    {
        if (request.Annotations is not { } items || items.Contains(null!))
            throw new ValidationException([new("Annotations", "Is required.")]);
        if (items.Count > Annotation.MaxPerImage)
            throw new ValidationException([new("Annotations", $"An image can have at most {Annotation.MaxPerImage}.")]);

        var errors = new List<ValidationError>();
        var result = new List<Annotation>();
        foreach (var (item, index) in items.Select((item, index) => (item, index)))
        {
            if (!AnnotationLabel.TryCreate(item.Label, out var label))
                errors.Add(new($"Annotations[{index}].Label", $"Must be non-empty and at most {AnnotationLabel.MaxLength} characters."));
            if (!AnnotationArea.TryCreate(item.X, item.Y, item.Radius, out var area))
                errors.Add(new($"Annotations[{index}]", FormattableString.Invariant(
                    $"The center must be between 0 and 1, and the radius between {AnnotationArea.MinRadius} and {AnnotationArea.MaxRadius}.")));
            Text.TryCreate(item.Description, out var description);

            if (label is not null && area is not null)
                result.Add(new Annotation(imageId, index + 1, label, description, area));
        }
        return errors.Count == 0 ? result : throw new ValidationException(errors);
    }
}
