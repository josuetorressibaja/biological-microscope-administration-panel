using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

public interface IImageRepository
{
    Task<List<ImageDto>> ListBySlideAsync(int slideId);
    Task<ImageDto> UploadAsync(int slideId, Stream fileStream, string fileName, int order, UpdateImageCalibrationDto calibration);
    Task<ImageDto> UpdateOrderAsync(int id, UpdateImageOrderDto dto);
    Task<ImageDto> UpdateCalibrationAsync(int id, UpdateImageCalibrationDto dto);
    Task DeleteAsync(int id);
}
