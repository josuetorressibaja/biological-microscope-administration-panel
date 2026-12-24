using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Storage;

/// <summary>Stores files in the local wwwroot/uploads folder. Used in development and by the desktop app.</summary>
internal class LocalFileStorageService : IFileStorageService
{
    private readonly string _uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

    public async Task<string> SaveAsync(Stream fileStream, string fileName)
    {
        var key = StoragePaths.NewKey(fileName);
        await WriteAsync(Path.Combine(_uploadsPath, key), fileStream, CancellationToken.None);
        return StoragePaths.ToUrl(key);
    }

    public Task SaveDerivedAsync(string fileUrl, string derivedName, Stream content, CancellationToken cancellationToken = default) =>
        WriteAsync(DerivedPath(fileUrl, derivedName), content, cancellationToken);

    public Task<Stream?> OpenAsync(string fileUrl, string? derivedName = null, CancellationToken cancellationToken = default)
    {
        var path = derivedName is null
            ? Path.Combine(_uploadsPath, StoragePaths.ToKey(fileUrl))
            : DerivedPath(fileUrl, derivedName);
        return Task.FromResult<Stream?>(File.Exists(path) ? File.OpenRead(path) : null);
    }

    public Task DeleteAsync(string fileUrl)
    {
        var original = Path.Combine(_uploadsPath, StoragePaths.ToKey(fileUrl));
        var derived = Path.Combine(_uploadsPath, StoragePaths.DerivedFolder(fileUrl));
        if (Directory.Exists(derived)) Directory.Delete(derived, recursive: true);
        if (File.Exists(original)) File.Delete(original);
        return Task.CompletedTask;
    }

    private string DerivedPath(string fileUrl, string derivedName) =>
        Path.Combine(_uploadsPath, StoragePaths.DerivedFolder(fileUrl), derivedName);

    private static async Task WriteAsync(string path, Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, cancellationToken);
    }
}
