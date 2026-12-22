using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

/// <summary>Persistence contract for the <see cref="Image"/> entity.</summary>
public interface IImageRepository
{
    /// <summary>Persists a new image and returns the entity with the DB-assigned id.</summary>
    Task<Image> CreateAsync(Image image);

    /// <summary>Returns the image with the given id (including its slide), or null if not found.</summary>
    Task<Image?> ReadAsync(int id);

    /// <summary>Returns all images for the given slide, ordered by <see cref="Image.Order"/>.</summary>
    Task<List<Image>> ListBySlideAsync(int slideId);

    /// <summary>Updates the order, objective and calibration of an existing image and returns the updated entity.</summary>
    Task<Image> UpdateAsync(Image image);

    /// <summary>
    /// Returns the oldest image waiting to be processed, counting a new attempt, or null if there is none.
    /// </summary>
    Task<Image?> TakeNextToProcessAsync();

    /// <summary>Marks an image as ready. Returns false if it no longer exists.</summary>
    Task<bool> SetReadyAsync(int id, int width, int height);

    /// <summary>Marks an image as failed. Returns false if it no longer exists.</summary>
    Task<bool> SetFailedAsync(int id, ImageProcessingError error);

    /// <summary>Records the first time an image was seen. Returns false if it already had been.</summary>
    Task<bool> SetFirstViewedAsync(int id, DateTime viewedAt);

    /// <summary>Queues a failed image for processing again. Returns false if it is not in a failed state.</summary>
    Task<bool> RequeueAsync(int id);

    /// <summary>Deletes the image with the given id.</summary>
    Task DeleteAsync(int id);
}
