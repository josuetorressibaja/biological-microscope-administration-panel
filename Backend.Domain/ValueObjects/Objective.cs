using System.Diagnostics.CodeAnalysis;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

/// <summary>Microscope objective an image was taken with, by its magnification: 4x, 10x, 40x or 100x.</summary>
public sealed class Objective : ValueObject
{
    /// <summary>Magnifications available on the microscope's revolver.</summary>
    public static readonly IReadOnlyList<int> Allowed = [4, 10, 40, 100];

    /// <summary>The magnification (e.g. 40 for a 40x objective).</summary>
    public int Value { get; }

    private Objective(int value) { Value = value; }

    /// <summary>Tries to create an <see cref="Objective"/>. Returns false if the magnification is not in <see cref="Allowed"/>.</summary>
    public static bool TryCreate(int value, [NotNullWhen(true)] out Objective? result)
    {
        result = null;
        if (!Allowed.Contains(value)) return false;
        result = new(value);
        return true;
    }

    /// <summary>Creates an <see cref="Objective"/> or throws <see cref="ValidationException"/> if the value is invalid.</summary>
    public static Objective Create(int value)
    {
        if (!TryCreate(value, out var result) || result is null)
            throw new ValidationException($"Objective must be one of: {string.Join(", ", Allowed)}.");
        return result;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
