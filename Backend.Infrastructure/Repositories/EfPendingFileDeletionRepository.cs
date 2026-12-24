using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

internal sealed class EfPendingFileDeletionRepository(AppDbContext context) : IPendingFileDeletionRepository
{
    public Task<List<PendingFileDeletion>> ListAsync() =>
        context.PendingFileDeletions.AsNoTracking().OrderBy(d => d.Id).ToListAsync();

    public Task CompleteAsync(int id) =>
        context.PendingFileDeletions.Where(d => d.Id == id).ExecuteDeleteAsync();
}
