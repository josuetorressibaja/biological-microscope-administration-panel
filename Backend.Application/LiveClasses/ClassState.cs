namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.LiveClasses;

/// <summary>
/// What the teacher is looking at. The position is a fraction of the image's size, and the zoom is relative
/// to the whole field, so it means the same on any screen. ImageId is null until the teacher's microscope opens.
/// </summary>
/// <param name="Structure">Label of the structure being pointed out.</param>
/// <param name="ShowNames">Whether every structure of the image is being shown.</param>
public sealed record ClassView(int SlideId, int? ImageId, double X, double Y, double Zoom, string? Structure, bool ShowNames)
{
    public const double MaxZoom = 100;
    public const int MaxStructureLength = 80;

    public static ClassView StartingAt(int slideId) => new(slideId, null, 0.5, 0.5, 1, null, false);

    public bool IsValid =>
        SlideId > 0 && X is >= 0 and <= 1 && Y is >= 0 and <= 1 && Zoom is > 0 and <= MaxZoom
        && (Structure is null || Structure.Length <= MaxStructureLength);
}

/// <summary>A class at a given moment. A higher version is more recent, whatever order they arrive in.</summary>
public sealed record ClassState(long Version, ClassView View, bool HostIsPresent, int Students, bool HasEnded);

/// <summary>What the teacher gets when starting a class: the code is for the students, the key is not.</summary>
public sealed record StartedClass(string Code, string HostKey);
