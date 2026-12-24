using System.Diagnostics.CodeAnalysis;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

/// <summary>Staining technique of a slide (e.g. "Gram", "Azul de lactofenol"). Maximum 100 characters.</summary>
public sealed class Stain : ValueObject
{
    public const int MaxLength = 100;

    /// <summary>The name of the stain.</summary>
    public string Value { get; }

    private Stain(string value) { Value = value; }

    /// <summary>Tries to create a <see cref="Stain"/>. Returns false if null, empty, or exceeds <see cref="MaxLength"/>.</summary>
    public static bool TryCreate(string? value, [NotNullWhen(true)] out Stain? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var trimmed = value.Trim();
        if (trimmed.Length > MaxLength) return false;
        result = new(trimmed);
        return true;
    }

    /// <summary>Creates a <see cref="Stain"/> or throws <see cref="ValidationException"/> if the value is invalid.</summary>
    public static Stain Create(string? value)
    {
        if (!TryCreate(value, out var result) || result is null)
            throw new ValidationException($"Stain must be non-empty and at most {MaxLength} characters.");
        return result;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
