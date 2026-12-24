using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services.Implementations;

/// <summary>Implements <see cref="IAnnotationService"/> by delegating to <see cref="IAnnotationRepository"/>.</summary>
internal class AnnotationService(IAnnotationRepository repository) : IAnnotationService
{
    public Task<List<Annotation>> ListByImageAsync(int imageId) => repository.ListByImageAsync(imageId);
    public Task<List<Annotation>> ReplaceAsync(int imageId, List<Annotation> annotations) =>
        repository.ReplaceAsync(imageId, annotations);
}
