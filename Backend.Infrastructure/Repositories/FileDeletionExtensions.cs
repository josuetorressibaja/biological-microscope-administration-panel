using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

internal static class FileDeletionExtensions
{
    /// <summary>
    /// Deletes <paramref name="target"/> and, in the same transaction, records the files of the
    /// <paramref name="images"/> that go with it (directly or in cascade) for removal from storage.
    /// Returns the number of target rows deleted.
    /// </summary>
    public static async Task<int> DeleteWithFilesAsync<T>(this AppDbContext context, IQueryable<T> target, IQueryable<Image> images)
        where T : class
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var files = await images.Select(i => i.FileUrl).ToListAsync();
        context.PendingFileDeletions.AddRange(files.Select(f => new PendingFileDeletion(f)));
        await context.SaveChangesAsync();
        var deleted = await target.ExecuteDeleteAsync();
        await transaction.CommitAsync();
        return deleted;
    }
}
