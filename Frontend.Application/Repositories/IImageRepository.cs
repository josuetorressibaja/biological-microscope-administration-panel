using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

public interface IImageRepository
{
    Task<List<ImageDto>> ListBySlideAsync(int slideId);
    Task<ImageDto> UploadAsync(int slideId, Stream fileStream, string fileName, int order, UpdateImageCalibrationDto calibration);
    Task<ImageDto> UpdateOrderAsync(int id, UpdateImageOrderDto dto);
    Task<ImageDto> UpdateCalibrationAsync(int id, UpdateImageCalibrationDto dto);

    /// <summary>Structures pointed out on an image, in the order of the guided tour.</summary>
    Task<List<AnnotationDto>> ListAnnotationsAsync(int id);

    /// <summary>Replaces all the annotations of an image.</summary>
    Task SaveAnnotationsAsync(int id, List<AnnotationDto> annotations);

    /// <summary>Queues a failed image for processing again.</summary>
    Task ReprocessAsync(int id);

    /// <summary>Token to append to image URLs, since an img tag can't send the session's credentials.</summary>
    Task<string> GetMediaTokenAsync();

    Task DeleteAsync(int id);
}
