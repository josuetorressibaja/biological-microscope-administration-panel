using System.Diagnostics.CodeAnalysis;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

/// <summary>
/// Calibration of an image: how many micrometers one pixel covers. Needed to draw a scale bar
/// and measure structures. Kept to <see cref="Decimals"/> decimal places.
/// </summary>
public sealed class MicronsPerPixel : ValueObject
{
    public const decimal Min = 0.001m;
    public const decimal Max = 100m;
    public const int Decimals = 5;

    /// <summary>Micrometers per pixel.</summary>
    public decimal Value { get; }

    private MicronsPerPixel(decimal value) { Value = value; }

    /// <summary>Tries to create a <see cref="MicronsPerPixel"/>. Returns false if the value is outside the allowed range.</summary>
    public static bool TryCreate(decimal value, [NotNullWhen(true)] out MicronsPerPixel? result)
    {
        result = null;
        if (value is < Min or > Max) return false;
        result = new(decimal.Round(value, Decimals));
        return true;
    }

    /// <summary>Creates a <see cref="MicronsPerPixel"/> or throws <see cref="ValidationException"/> if the value is invalid.</summary>
    public static MicronsPerPixel Create(decimal value)
    {
        if (!TryCreate(value, out var result) || result is null)
            throw new ValidationException(FormattableString.Invariant($"Microns per pixel must be between {Min} and {Max}."));
        return result;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
