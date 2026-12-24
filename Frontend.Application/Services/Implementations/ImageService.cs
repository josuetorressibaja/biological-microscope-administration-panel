using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services.Implementations;

internal class ImageService(IImageRepository repository) : IImageService
{
    public Task<List<ImageDto>> ListBySlideAsync(int slideId) => repository.ListBySlideAsync(slideId);
    public Task<ImageDto> UploadAsync(int slideId, Stream fileStream, string fileName, int order, UpdateImageCalibrationDto calibration) =>
        repository.UploadAsync(slideId, fileStream, fileName, order, calibration);
    public Task<ImageDto> UpdateOrderAsync(int id, UpdateImageOrderDto dto) => repository.UpdateOrderAsync(id, dto);
    public Task<ImageDto> UpdateCalibrationAsync(int id, UpdateImageCalibrationDto dto) => repository.UpdateCalibrationAsync(id, dto);
    public Task<List<AnnotationDto>> ListAnnotationsAsync(int id) => repository.ListAnnotationsAsync(id);
    public Task SaveAnnotationsAsync(int id, List<AnnotationDto> annotations) => repository.SaveAnnotationsAsync(id, annotations);
    public Task ReprocessAsync(int id) => repository.ReprocessAsync(id);
    public Task<string> GetMediaTokenAsync() => repository.GetMediaTokenAsync();
    public Task DeleteAsync(int id) => repository.DeleteAsync(id);
}
