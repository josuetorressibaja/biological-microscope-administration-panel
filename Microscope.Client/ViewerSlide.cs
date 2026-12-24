namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client;

/// <summary>What the viewer needs to know about a slide. Sent by the server inside the page.</summary>
public sealed record ViewerSlide(string Code, string Name, List<ViewerImage> Images);

/// <summary>An image that can be put on the stage. Objective and calibration are null when unknown.</summary>
public sealed record ViewerImage(
    int Id, string TilesUrl, string ThumbnailUrl, int Width, int Height, int? Objective, double? MicronsPerPixel);
