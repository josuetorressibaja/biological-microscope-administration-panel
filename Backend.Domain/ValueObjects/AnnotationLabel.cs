using System.Diagnostics.CodeAnalysis;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

/// <summary>Name of the structure an annotation points at (e.g. "Heterocisto"). Maximum 80 characters.</summary>
public sealed class AnnotationLabel : ValueObject
{
    public const int MaxLength = 80;

    /// <summary>The name of the structure.</summary>
    public string Value { get; }

    private AnnotationLabel(string value) { Value = value; }

    /// <summary>Tries to create a label. Returns false if null, empty, or exceeds <see cref="MaxLength"/>.</summary>
    public static bool TryCreate(string? value, [NotNullWhen(true)] out AnnotationLabel? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var trimmed = value.Trim();
        if (trimmed.Length > MaxLength) return false;
        result = new(trimmed);
        return true;
    }

    /// <summary>Creates a label or throws <see cref="ValidationException"/> if the value is invalid.</summary>
    public static AnnotationLabel Create(string? value)
    {
        if (!TryCreate(value, out var result))
            throw new ValidationException($"Label must be non-empty and at most {MaxLength} characters.");
        return result;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
