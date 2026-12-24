using System.Text.Json.Serialization;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client;

/// <summary>
/// What the viewer needs to know about a slide. Sent by the server inside the page, or read from the
/// public API, which uses the same names.
/// </summary>
public sealed record ViewerSlide(string Code, string Name, List<ViewerImage> Images, int Id = 0);

/// <summary>An image that can be put on the stage. Objective and calibration are null when unknown.</summary>
public sealed record ViewerImage(
    int Id, string TilesUrl, string ThumbnailUrl, int Width, int Height, int? Objective, double? MicronsPerPixel,
    List<ViewerAnnotation>? Annotations = null)
{
    [JsonIgnore]
    public IReadOnlyList<ViewerAnnotation> Marks => Annotations ?? [];
}

/// <summary>
/// A structure pointed out by the lab: a circle centered at a fraction of the image's width and height,
/// with a radius that is a fraction of its width.
/// </summary>
public sealed record ViewerAnnotation(int Id, string Label, string? Description, double X, double Y, double Radius)
{
    public Point CenterIn(ViewerImage image) => new(X * image.Width, Y * image.Height);

    public double RadiusIn(ViewerImage image) => Radius * image.Width;

    /// <summary>Whether a point of the image is inside, or at most <paramref name="tolerance"/> pixels away.</summary>
    public bool Contains(ViewerImage image, Point point, double tolerance = 0) =>
        CenterIn(image).DistanceTo(point) <= RadiusIn(image) + tolerance;

    /// <summary>Several annotations with the same label are examples of the same structure.</summary>
    public bool Is(string label) => string.Equals(Label, label, StringComparison.CurrentCultureIgnoreCase);
}
