namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.LiveClasses;

/// <summary>Codes as people type them.</summary>
public static class ClassCode
{
    /// <summary>Ignores case, spaces and dashes: "abc 234" is ABC234.</summary>
    public static string Normalize(string? text) =>
        string.Concat((text ?? "").Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();
}
