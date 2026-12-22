using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Application service contract for <see cref="Image"/> use cases.</summary>
public interface IImageService
{
    /// <summary>Creates a new image.</summary>
    Task<Image> CreateAsync(Image image);

    /// <summary>Returns the image with the given id, or null if not found.</summary>
    Task<Image?> FindByIdAsync(int id);

    /// <summary>Returns all images for the given slide, ordered by display position.</summary>
    Task<List<Image>> FindBySlideAsync(int slideId);

    /// <summary>Updates the order, objective and calibration of an existing image.</summary>
    Task<Image> UpdateAsync(Image image);

    /// <summary>Queues a failed image for processing again. Returns false if it is not in a failed state.</summary>
    Task<bool> ReprocessAsync(int id);

    /// <summary>Deletes the image with the given id.</summary>
    Task DeleteAsync(int id);
}
