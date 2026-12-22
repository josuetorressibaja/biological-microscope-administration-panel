using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

/// <summary>Persistence contract for <see cref="SlideUsage"/>.</summary>
public interface IUsageRepository
{
    /// <summary>Counts one more event. Safe to call at the same time for the same slide.</summary>
    Task IncrementAsync(DateOnly date, int slideId, UsageEvent usageEvent);

    /// <summary>Returns the counts from the given day on.</summary>
    Task<List<SlideUsage>> ListSinceAsync(DateOnly date);

    /// <summary>Returns every slide, without its images.</summary>
    Task<List<Slide>> ListSlidesAsync();
}
