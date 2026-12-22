using System.Diagnostics.CodeAnalysis;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

/// <summary>
/// Circle over an image. The center is a fraction of the image's width and height, and the radius a
/// fraction of its width, so it doesn't depend on the resolution.
/// </summary>
public sealed class AnnotationArea : ValueObject
{
    public const double MinRadius = 0.001;
    public const double MaxRadius = 0.5;

    public double X { get; }
    public double Y { get; }
    public double Radius { get; }

    private AnnotationArea(double x, double y, double radius)
    {
        X = x;
        Y = y;
        Radius = radius;
    }

    /// <summary>Tries to create an area. Returns false if the center is outside the image or the radius out of range.</summary>
    public static bool TryCreate(double x, double y, double radius, [NotNullWhen(true)] out AnnotationArea? result)
    {
        // Written so that NaN, which fails every comparison, is rejected.
        var valid = x is >= 0 and <= 1 && y is >= 0 and <= 1 && radius is >= MinRadius and <= MaxRadius;
        result = valid ? new(x, y, radius) : null;
        return valid;
    }

    /// <summary>Creates an area or throws <see cref="ValidationException"/> if the values are invalid.</summary>
    public static AnnotationArea Create(double x, double y, double radius)
    {
        if (!TryCreate(x, y, radius, out var result))
            throw new ValidationException("The area must be centered inside the image and have a valid radius.");
        return result;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return X;
        yield return Y;
        yield return Radius;
    }
}
