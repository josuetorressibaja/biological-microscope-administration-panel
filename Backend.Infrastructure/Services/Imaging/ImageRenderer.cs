using NetVips;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Imaging;

/// <summary>The original can't be turned into tiles, and trying again won't help.</summary>
internal sealed class ImageRejectedException(ImageProcessingError error, Exception? inner = null)
    : Exception($"Image rejected: {error}.", inner)
{
    public ImageProcessingError Error { get; } = error;
}

/// <summary>Generates an image's thumbnail and its Deep Zoom pyramid with libvips.</summary>
internal static class ImageRenderer
{
    public const string ThumbnailName = "thumbnail.jpg";
    public const int ThumbnailSize = 480;
    public const long MaxPixels = 400_000_000;

    private const int TileSize = 254;
    private const int TileOverlap = 1;

    static ImageRenderer()
    {
        // Keep memory low: the worker shares a small container with the API.
        NetVips.NetVips.Concurrency = 1;
        Cache.Max = 0;
        // Uploaded files only go through the loaders that libvips considers safe for untrusted input.
        NetVips.NetVips.BlockUntrusted = true;
    }

    /// <summary>
    /// Writes thumbnail.jpg, tiles.dzi and tiles_files/ to <paramref name="outputFolder"/> and returns
    /// the image's size in pixels.
    /// </summary>
    public static (int Width, int Height) Render(string sourcePath, string outputFolder)
    {
        try
        {
            using var source = NetVips.Image.NewFromFile(sourcePath, failOn: Enums.FailOn.Error);
            if ((long)source.Width * source.Height > MaxPixels)
                throw new ImageRejectedException(ImageProcessingError.TooLarge);

            using var upright = source.Autorot();
            using var rgb = upright.Colourspace(Enums.Interpretation.Srgb);
            // JPEG has no transparency.
            using var image = rgb.HasAlpha() ? rgb.Flatten(background: [255, 255, 255]) : rgb.Copy();

            using (var thumbnail = image.ThumbnailImage(ThumbnailSize, height: ThumbnailSize, size: Enums.Size.Down))
                thumbnail.Jpegsave(Path.Combine(outputFolder, ThumbnailName), q: 85, keep: Enums.ForeignKeep.None);

            image.Dzsave(Path.Combine(outputFolder, "tiles"), suffix: ".jpg[Q=85]",
                tileSize: TileSize, overlap: TileOverlap, keep: Enums.ForeignKeep.None);

            // Metadata that libvips writes next to the tiles; viewers don't use it.
            File.Delete(Path.Combine(outputFolder, "tiles_files", "vips-properties.xml"));

            return (image.Width, image.Height);
        }
        catch (VipsException ex)
        {
            throw new ImageRejectedException(ImageProcessingError.InvalidImage, ex);
        }
    }
}
