using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Use cases for the annotations of an image.</summary>
public interface IAnnotationService
{
    /// <summary>Returns the annotations of an image, by position.</summary>
    Task<List<Annotation>> ListByImageAsync(int imageId);

    /// <summary>Replaces every annotation of an image with the given ones, all or nothing.</summary>
    Task<List<Annotation>> ReplaceAsync(int imageId, List<Annotation> annotations);
}
