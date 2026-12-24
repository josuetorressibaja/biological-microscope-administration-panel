using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Slides;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

public interface ISlideService
{
    Task<SlideDetailDto?> FindByIdAsync(int id);
    Task<List<SlideDto>> ListByBoxAsync(int boxId);
    Task<PagedSlidesDto> SearchAsync(string? search, int? boxId, int page, int pageSize);
    Task<SlideDto> CreateAsync(CreateSlideDto dto);
    Task<SlideDto> UpdateAsync(int id, UpdateSlideDto dto);
    Task<SlideDto> SetPublishedAsync(int id, bool isPublished);
    Task DeleteAsync(int id);

    /// <summary>Starts a live class on a published slide.</summary>
    Task<StartedClassDto> StartClassAsync(int id);
}
