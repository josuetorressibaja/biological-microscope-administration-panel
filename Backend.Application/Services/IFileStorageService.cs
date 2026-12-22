namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Contract for storing image files and the files derived from them (thumbnail, tiles).</summary>
public interface IFileStorageService
{
    /// <summary>Saves an original file and returns the path that identifies it.</summary>
    Task<string> SaveAsync(Stream fileStream, string fileName);

    /// <summary>Saves a file derived from the original, replacing it if it exists.</summary>
    Task SaveDerivedAsync(string fileUrl, string derivedName, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Opens the original or, if a name is given, one of its derived files. Null if it doesn't exist.</summary>
    Task<Stream?> OpenAsync(string fileUrl, string? derivedName = null, CancellationToken cancellationToken = default);

    /// <summary>Deletes the original and everything derived from it. Does nothing if it doesn't exist.</summary>
    Task DeleteAsync(string fileUrl);
}
