using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

/// <summary>
/// A structure pointed out by the lab on an <see cref="Image"/>. Several annotations with the same
/// label are examples of the same structure.
/// </summary>
public class Annotation
{
    /// <summary>Most annotations an image can have.</summary>
    public const int MaxPerImage = 40;

    /// <summary>Unique auto-incremental identifier.</summary>
    public int Id { get; }

    /// <summary>Foreign key to the annotated image.</summary>
    public int ImageId { get; private set; }

    /// <summary>Place within the image's annotations, from 1. It is also the order of the guided tour.</summary>
    public int Position { get; private set; }

    /// <summary>Name of the structure.</summary>
    public AnnotationLabel Label { get; private set; } = null!;

    /// <summary>Optional explanation of the structure.</summary>
    public Text? Description { get; private set; }

    /// <summary>Center of the circle, as a fraction of the image's width.</summary>
    public double X { get; private set; }

    /// <summary>Center of the circle, as a fraction of the image's height.</summary>
    public double Y { get; private set; }

    /// <summary>Radius of the circle, as a fraction of the image's width.</summary>
    public double Radius { get; private set; }

    /// <summary>Used by EF Core.</summary>
    private Annotation() { }

    /// <summary>Constructor for a new annotation (no id; assigned by the DB).</summary>
    public Annotation(int imageId, int position, AnnotationLabel label, Text? description, AnnotationArea area)
    {
        ImageId = imageId;
        Position = position;
        Label = label;
        Description = description;
        X = area.X;
        Y = area.Y;
        Radius = area.Radius;
    }
}
