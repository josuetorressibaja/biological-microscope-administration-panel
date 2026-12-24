using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Imaging;

/// <summary>Downloads an original, renders its thumbnail and tiles, and saves them next to it.</summary>
internal sealed class ImageProcessor(IFileStorageService storage)
{
    private const int MaxParallelUploads = 8;

    /// <exception cref="ImageRejectedException">The image can't be processed; retrying won't help.</exception>
    public async Task<(int Width, int Height)> ProcessAsync(string fileUrl, CancellationToken cancellationToken)
    {
        var workFolder = Directory.CreateTempSubdirectory("biomicroscope-");
        try
        {
            var sourcePath = Path.Combine(workFolder.FullName, "source");
            await using (var original = await storage.OpenAsync(fileUrl, cancellationToken: cancellationToken)
                ?? throw new ImageRejectedException(ImageProcessingError.FileMissing))
            await using (var source = File.Create(sourcePath))
                await original.CopyToAsync(source, cancellationToken);

            var output = workFolder.CreateSubdirectory("output").FullName;
            var size = await Task.Run(() => ImageRenderer.Render(sourcePath, output), cancellationToken);

            await Parallel.ForEachAsync(Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories),
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelUploads, CancellationToken = cancellationToken },
                async (path, ct) =>
                {
                    var name = Path.GetRelativePath(output, path).Replace(Path.DirectorySeparatorChar, '/');
                    await using var file = File.OpenRead(path);
                    await storage.SaveDerivedAsync(fileUrl, name, file, ct);
                });
            return size;
        }
        finally
        {
            workFolder.Delete(recursive: true);
        }
    }
}
