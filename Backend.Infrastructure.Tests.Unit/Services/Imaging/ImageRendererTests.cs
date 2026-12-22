using NetVips;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Imaging;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Services.Imaging;

/// <summary>Runs the real libvips on small generated images.</summary>
public sealed class ImageRendererTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("renderer-tests-");

    public void Dispose() => _folder.Delete(recursive: true);

    private string PathOf(string name) => Path.Combine(_folder.FullName, name);

    private (int Width, int Height) Render(string source) => ImageRenderer.Render(PathOf(source), _folder.FullName);

    [Fact]
    public void Render_LargeImage_WritesThumbnailAndFullPyramid()
    {
        // Arrange
        using (var image = NetVips.Image.Black(1000, 600, bands: 3)) image.WriteToFile(PathOf("source.png"));

        // Act
        var size = Render("source.png");

        // Assert
        Assert.Equal((1000, 600), size);
        using var thumbnail = NetVips.Image.NewFromFile(PathOf("thumbnail.jpg"));
        Assert.Equal((480, 288), (thumbnail.Width, thumbnail.Height));
        Assert.Contains("Width=\"1000\"", File.ReadAllText(PathOf("tiles.dzi")));
        // 1000 px needs levels 0 to 10; the last one is full size: 4 x 3 tiles of 254 px.
        Assert.Equal(11, Directory.GetDirectories(PathOf("tiles_files")).Length);
        Assert.Equal(12, Directory.GetFiles(PathOf("tiles_files/10"), "*.jpg").Length);
    }

    [Fact]
    public void Render_TransparentImage_GetsAWhiteBackground()
    {
        // Arrange
        using (var image = NetVips.Image.Black(20, 20, bands: 4).Copy(interpretation: Enums.Interpretation.Srgb))
            image.WriteToFile(PathOf("source.png"));

        // Act
        Render("source.png");

        // Assert
        using var thumbnail = NetVips.Image.NewFromFile(PathOf("thumbnail.jpg"));
        Assert.All(thumbnail.Getpoint(10, 10), band => Assert.True(band > 250));
    }

    [Fact]
    public void Render_SixteenBitGrayscaleTiff_KeepsItsBrightness()
    {
        // Arrange: mid-gray, as saved by many microscope cameras.
        using (var image = (NetVips.Image.Black(20, 20) + 32768)
            .Cast(Enums.BandFormat.Ushort).Copy(interpretation: Enums.Interpretation.Grey16))
            image.WriteToFile(PathOf("source.tif"));

        // Act
        Render("source.tif");

        // Assert
        using var thumbnail = NetVips.Image.NewFromFile(PathOf("thumbnail.jpg"));
        Assert.InRange(thumbnail.Getpoint(10, 10)[0], 120, 136);
    }

    [Fact]
    public void Render_NotAnImage_IsRejected()
    {
        File.WriteAllText(PathOf("source.jpg"), "<html>not an image</html>");

        var exception = Assert.Throws<ImageRejectedException>(() => Render("source.jpg"));

        Assert.Equal(ImageProcessingError.InvalidImage, exception.Error);
    }

    [Fact]
    public void Render_TruncatedImage_IsRejected()
    {
        // Arrange
        using (var noise = NetVips.Image.Gaussnoise(400, 400)) noise.WriteToFile(PathOf("whole.jpg"));
        var bytes = File.ReadAllBytes(PathOf("whole.jpg"));
        File.WriteAllBytes(PathOf("source.jpg"), bytes[..(bytes.Length / 2)]);

        // Act
        var exception = Assert.Throws<ImageRejectedException>(() => Render("source.jpg"));

        // Assert
        Assert.Equal(ImageProcessingError.InvalidImage, exception.Error);
    }

    [Fact]
    public void Render_TooManyPixels_IsRejected()
    {
        using (var image = NetVips.Image.Black(20_001, 20_000)) image.WriteToFile(PathOf("source.png"));

        var exception = Assert.Throws<ImageRejectedException>(() => Render("source.png"));

        Assert.Equal(ImageProcessingError.TooLarge, exception.Error);
    }
}
