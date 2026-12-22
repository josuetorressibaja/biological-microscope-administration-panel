namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Live;

/// <summary>
/// What the teacher is looking at, as sent through the server. The position is a fraction of the image's size
/// and the zoom is relative to the whole field, so it means the same on any screen.
/// </summary>
public sealed record ClassView(int SlideId, int? ImageId, double X, double Y, double Zoom, string? Structure, bool ShowNames);

/// <summary>A class at a given moment. A higher version is more recent, whatever order they arrive in.</summary>
public sealed record ClassState(long Version, ClassView View, bool HostIsPresent, int Students, bool HasEnded);

/// <summary>The part of the public collection needed to choose a slide.</summary>
public sealed record SlideCollection(List<SlideGroup> Groups);
public sealed record SlideGroup(string Name, List<SlideBox> Boxes);
public sealed record SlideBox(List<SlideOption> Slides);
public sealed record SlideOption(int Id, string Code, string Name, string? CoverUrl);
