using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Diagnostics;

/// <summary>
/// The application's own traces and metrics. They cost nothing unless the host collects them.
/// </summary>
public static class Telemetry
{
    public const string Name = "BioMicroscope";

    public static readonly ActivitySource Source = new(Name);
    private static readonly Meter Meter = new(Name);

    /// <summary>How long images take to process, by outcome.</summary>
    public static readonly Histogram<double> ProcessingDuration =
        Meter.CreateHistogram<double>("biomicroscope.image.processing.duration", "s", "Time to render an image's tiles");

    /// <summary>Images opened in the microscope, by objective.</summary>
    public static readonly Counter<long> ImagesOpened =
        Meter.CreateCounter<long>("biomicroscope.image.opened", "{image}", "Images opened in the virtual microscope");

    /// <summary>
    /// Starts a step of the trace an image began when it was uploaded, which may have been hours ago and in
    /// another run of the application. The current request, if any, is linked.
    /// </summary>
    public static Activity? StartImageStep(string name, string? traceParent, int imageId)
    {
        var activity = ActivityContext.TryParse(traceParent, null, isRemote: true, out var upload)
            ? Source.StartActivity(name, ActivityKind.Internal, upload,
                links: Activity.Current is { } current ? [new ActivityLink(current.Context)] : null)
            : Source.StartActivity(name);
        return activity?.SetTag("image.id", imageId);
    }
}
