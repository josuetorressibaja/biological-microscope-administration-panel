namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Usage;

/// <summary>Use of the virtual microscope. Daily has every day of the period; slides come from most to least opened.</summary>
public record UsageReportDto(List<DailyOpeningsDto> Daily, List<ObjectiveUseDto> Objectives, List<SlideUseDto> Slides);
public record DailyOpeningsDto(DateOnly Date, int Openings);
public record ObjectiveUseDto(int Objective, int ImagesOpened);
public record SlideUseDto(int Id, string Code, string Name, bool IsPublished, int Openings, int LiveClasses);
