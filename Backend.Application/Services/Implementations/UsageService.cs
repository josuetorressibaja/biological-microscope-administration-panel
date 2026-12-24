using UCR.EB.BioMicroscopeAdmin.Backend.Application.Diagnostics;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services.Implementations;

internal sealed class UsageService(IUsageRepository usage, IImageRepository images, TimeProvider time) : IUsageService
{
    // Costa Rica has no daylight saving time.
    private static readonly TimeSpan CostaRica = TimeSpan.FromHours(-6);

    private static readonly (int Objective, UsageEvent Event)[] ObjectiveEvents =
    [
        (4, UsageEvent.Objective4), (10, UsageEvent.Objective10), (40, UsageEvent.Objective40), (100, UsageEvent.Objective100),
    ];

    private DateOnly Today => DateOnly.FromDateTime(time.GetUtcNow().ToOffset(CostaRica).DateTime);

    public async Task<bool> RecordImageOpenedAsync(int imageId, bool isFirst)
    {
        if (await images.ReadAsync(imageId) is not { Status: ImageStatus.Ready, Slide.IsPublished: true } image) return false;

        if (isFirst) await usage.IncrementAsync(Today, image.SlideId, UsageEvent.Opening);
        foreach (var (objective, usageEvent) in ObjectiveEvents)
            if (image.Objective?.Value == objective) await usage.IncrementAsync(Today, image.SlideId, usageEvent);
        Telemetry.ImagesOpened.Add(1, new KeyValuePair<string, object?>("objective", image.Objective?.Value));

        await TraceFirstViewAsync(image);
        return true;
    }

    /// <summary>Closes the trace that began with the upload: someone finally saw the image.</summary>
    private async Task TraceFirstViewAsync(Image image)
    {
        var now = time.GetUtcNow().UtcDateTime;
        if (image.FirstViewedAt is not null || !await images.SetFirstViewedAsync(image.Id, now) || image.TraceParent is null) return;

        using var activity = Telemetry.StartImageStep("first view of image", image.TraceParent, image.Id);
        activity?.SetTag("image.seconds_since_upload", Math.Round((now - image.UploadedAt).TotalSeconds));
    }

    public Task RecordClassStartedAsync(int slideId) => usage.IncrementAsync(Today, slideId, UsageEvent.LiveClass);

    public async Task<UsageReport> GetReportAsync(int days)
    {
        var from = Today.AddDays(1 - days);
        var counts = await usage.ListSinceAsync(from);
        var slides = await usage.ListSlidesAsync();

        int Total(IEnumerable<SlideUsage> source, UsageEvent usageEvent) =>
            source.Where(u => u.Event == usageEvent).Sum(u => u.Count);

        var byDate = counts.ToLookup(u => u.Date);
        var bySlide = counts.ToLookup(u => u.SlideId);
        return new UsageReport(
            Enumerable.Range(0, days).Select(from.AddDays)
                .Select(date => new DailyOpenings(date, Total(byDate[date], UsageEvent.Opening))).ToList(),
            ObjectiveEvents.Select(o => new ObjectiveUse(o.Objective, Total(counts, o.Event))).ToList(),
            slides.Where(s => s.IsPublished || bySlide.Contains(s.Id))
                .Select(s => new SlideUse(s.Id, s.Code.Value, s.Name.Value, s.IsPublished,
                    Total(bySlide[s.Id], UsageEvent.Opening), Total(bySlide[s.Id], UsageEvent.LiveClass)))
                .OrderByDescending(s => s.Openings).ThenByDescending(s => s.LiveClasses).ThenBy(s => s.Name)
                .ToList());
    }
}
