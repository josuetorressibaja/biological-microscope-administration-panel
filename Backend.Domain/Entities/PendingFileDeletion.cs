using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

/// <summary>
/// File whose image was deleted and that still has to be removed from storage. Recorded in the same
/// transaction as the deletion, so a crash or a storage outage never leaves an orphaned file behind.
/// </summary>
public class PendingFileDeletion(ImageUrl fileUrl)
{
    /// <summary>Unique auto-incremental identifier.</summary>
    public int Id { get; private set; }

    /// <summary>Path of the deleted image's original file.</summary>
    public ImageUrl FileUrl { get; } = fileUrl;
}
