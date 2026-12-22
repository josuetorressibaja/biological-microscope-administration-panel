using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

/// <summary>Files left to remove from storage. Entries are added by the repositories that delete images.</summary>
public interface IPendingFileDeletionRepository
{
    /// <summary>Returns every pending deletion, oldest first.</summary>
    Task<List<PendingFileDeletion>> ListAsync();

    /// <summary>Marks a deletion as done.</summary>
    Task CompleteAsync(int id);
}
