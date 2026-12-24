namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Annotations;

/// <summary>
/// A structure pointed out on an image: a circle whose center is a fraction of the image's width and
/// height, and whose radius is a fraction of its width.
/// </summary>
public record AnnotationResponse(int Id, string Label, string? Description, double X, double Y, double Radius);

/// <summary>An annotation to save.</summary>
public record AnnotationRequest(string? Label, string? Description, double X, double Y, double Radius);

/// <summary>Request body for replacing the annotations of an image. Their order is the order of the guided tour.</summary>
public record ReplaceAnnotationsRequest(List<AnnotationRequest>? Annotations);
