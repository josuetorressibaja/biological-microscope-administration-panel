using Microsoft.Extensions.Configuration;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Storage;

/// <summary>Connection to an S3-compatible bucket, read from the "Storage:S3" configuration section.</summary>
internal sealed record S3StorageSettings(string ServiceUrl, string Bucket, string AccessKey, string SecretKey)
{
    public const string SectionName = "Storage:S3";

    /// <summary>Returns the settings, or null when none is set. A partial configuration is an error.</summary>
    public static S3StorageSettings? FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        string[] names = [nameof(ServiceUrl), nameof(Bucket), nameof(AccessKey), nameof(SecretKey)];
        var missing = names.Where(n => string.IsNullOrWhiteSpace(section[n])).ToList();

        if (missing.Count == names.Length) return null;
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Incomplete S3 storage configuration. Missing: {string.Join(", ", missing.Select(n => $"{SectionName}:{n}"))}.");

        return new S3StorageSettings(
            section[nameof(ServiceUrl)]!.Trim(), section[nameof(Bucket)]!.Trim(),
            section[nameof(AccessKey)]!.Trim(), section[nameof(SecretKey)]!.Trim());
    }
}
