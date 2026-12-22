using Microsoft.AspNetCore.OutputCaching;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Caching;

/// <summary>Output cache for the public API. Entries share one tag, so any catalog change clears them all.</summary>
public sealed class PublicCollectionCache(IOutputCacheStore store) : IPublicCollectionCache
{
    public const string Policy = "public-collection";
    public const string Tag = "public-collection";

    /// <summary>Upper bound on staleness, in case an eviction races with a request already in progress.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(5);

    // Not tied to any request's cancellation: the change it reflects has already happened.
    public async Task InvalidateAsync() => await store.EvictByTagAsync(Tag, CancellationToken.None);

    public static void Configure(OutputCacheOptions options) =>
        // Ignoring the query string stops "?x=1", "?x=2"... from filling the cache with copies.
        options.AddPolicy(Policy, p => p.Expire(Duration).Tag(Tag).SetVaryByQuery([]));
}
