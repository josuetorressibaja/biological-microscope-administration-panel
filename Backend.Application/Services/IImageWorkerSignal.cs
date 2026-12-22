namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Wakes the background image worker. The work itself is recorded in the database.</summary>
public interface IImageWorkerSignal
{
    /// <summary>Tells the worker there may be images to process or files to delete.</summary>
    void Notify();
}
