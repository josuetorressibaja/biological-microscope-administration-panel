namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

/// <summary>
/// A structure pointed out on an image: a circle centered at a fraction of its width and height, with a
/// radius that is a fraction of its width.
/// </summary>
public record AnnotationDto(string Label, string? Description, double X, double Y, double Radius)
{
    /// <summary>Limits enforced by the backend.</summary>
    public const int MaxPerImage = 40;
    public const int MaxLabelLength = 80;
    public const double MinRadius = 0.001;
    public const double MaxRadius = 0.5;
}
