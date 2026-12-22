namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

/// <summary>What people do with a slide in the virtual microscope.</summary>
public enum UsageEvent
{
    /// <summary>The slide was put on the stage.</summary>
    Opening,

    /// <summary>One of its images was looked at, by objective.</summary>
    Objective4,
    Objective10,
    Objective40,
    Objective100,

    /// <summary>A live class was started on it.</summary>
    LiveClass,
}

/// <summary>How many times something happened to a slide in a day. Only totals are kept: nothing tells who.</summary>
public class SlideUsage(DateOnly date, int slideId, UsageEvent @event, int count)
{
    /// <summary>Day in Costa Rica.</summary>
    public DateOnly Date { get; } = date;
    public int SlideId { get; } = slideId;
    public UsageEvent Event { get; } = @event;
    public int Count { get; } = count;
}
