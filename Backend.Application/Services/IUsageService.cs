namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Use of the virtual microscope, in totals per day.</summary>
public interface IUsageService
{
    /// <summary>
    /// Counts that an image was opened. Returns false, and counts nothing, if it isn't public.
    /// </summary>
    /// <param name="isFirst">Whether it is the first image seen of its slide, which counts as opening the slide.</param>
    Task<bool> RecordImageOpenedAsync(int imageId, bool isFirst);

    /// <summary>Counts that a live class was started on a slide.</summary>
    Task RecordClassStartedAsync(int slideId);

    /// <summary>Summarizes the last days, today included.</summary>
    Task<UsageReport> GetReportAsync(int days);
}

/// <param name="Daily">Every day of the period, in order, including those without use.</param>
/// <param name="Objectives">Every objective of the microscope, from the lowest.</param>
/// <param name="Slides">Slides with any use, and published ones without it; the most opened first.</param>
public sealed record UsageReport(
    List<DailyOpenings> Daily, List<ObjectiveUse> Objectives, List<SlideUse> Slides);

public sealed record DailyOpenings(DateOnly Date, int Openings);
public sealed record ObjectiveUse(int Objective, int ImagesOpened);
public sealed record SlideUse(int Id, string Code, string Name, bool IsPublished, int Openings, int LiveClasses);
