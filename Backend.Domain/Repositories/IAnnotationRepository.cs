using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

/// <summary>Persistence contract for the <see cref="Annotation"/> entity.</summary>
public interface IAnnotationRepository
{
    /// <summary>Returns the annotations of an image, by position.</summary>
    Task<List<Annotation>> ListByImageAsync(int imageId);

    /// <summary>Replaces every annotation of an image with the given ones, all or nothing.</summary>
    Task<List<Annotation>> ReplaceAsync(int imageId, List<Annotation> annotations);
}
