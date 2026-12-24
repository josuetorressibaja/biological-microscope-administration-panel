using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

public interface IImageRepository
{
    Task<List<ImageDto>> ListBySlideAsync(int slideId);
    Task<ImageDto> UploadAsync(int slideId, Stream fileStream, string fileName, int order, UpdateImageCalibrationDto calibration);
    Task<ImageDto> UpdateOrderAsync(int id, UpdateImageOrderDto dto);
    Task<ImageDto> UpdateCalibrationAsync(int id, UpdateImageCalibrationDto dto);

    /// <summary>Queues a failed image for processing again.</summary>
    Task ReprocessAsync(int id);

    /// <summary>Token to append to image URLs, since an img tag can't send the session's credentials.</summary>
    Task<string> GetMediaTokenAsync();

    Task DeleteAsync(int id);
}
