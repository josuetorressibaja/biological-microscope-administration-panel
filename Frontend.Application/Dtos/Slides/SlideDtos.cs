using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Slides;

public record SlideDto(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, string? Stain, bool IsPublished);
public record PagedSlidesDto(List<SlideDto> Items, int TotalCount, int Page, int PageSize);
public record SlideDetailDto(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, List<ImageDto> Images, string? Stain, bool IsPublished);
public record CreateSlideDto(string Code, string Name, int BoxId, string? Description, string? Observations, string? Stain);
public record UpdateSlideDto(string? Description, string? Observations, string? Stain);

/// <summary>A live class just started: the code is for the students, the key only for whoever leads it.</summary>
public record StartedClassDto(string Code, string HostKey);
