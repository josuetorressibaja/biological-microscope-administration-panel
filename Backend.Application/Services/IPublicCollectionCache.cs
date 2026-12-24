namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Cache in front of the public API.</summary>
public interface IPublicCollectionCache
{
    /// <summary>Drops every cached response, so the next request sees the current data.</summary>
    Task InvalidateAsync();
}
