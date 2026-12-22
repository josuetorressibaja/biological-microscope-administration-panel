using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

internal sealed class EfAnnotationRepository(AppDbContext context) : IAnnotationRepository
{
    public Task<List<Annotation>> ListByImageAsync(int imageId) =>
        context.Annotations.AsNoTracking()
            .Where(a => a.ImageId == imageId)
            .OrderBy(a => a.Position)
            .ToListAsync();

    public async Task<List<Annotation>> ReplaceAsync(int imageId, List<Annotation> annotations)
    {
        // A single SaveChanges is a single transaction.
        context.Annotations.RemoveRange(await context.Annotations.Where(a => a.ImageId == imageId).ToListAsync());
        context.Annotations.AddRange(annotations);
        await context.SaveChangesAsync();
        return annotations;
    }
}
