using Microsoft.AspNetCore.OutputCaching;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Caching;

/// <summary>Output cache for the public API. Entries share one tag, so any catalog change clears them all.</summary>
public static class PublicCollectionCache
{
    public const string Policy = "public-collection";
    public const string Tag = "public-collection";

    /// <summary>Upper bound on staleness, in case an eviction races with a request already in progress.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(5);

    public static void Configure(OutputCacheOptions options) =>
        // Ignoring the query string stops "?x=1", "?x=2"... from filling the cache with copies.
        options.AddPolicy(Policy, p => p.Expire(Duration).Tag(Tag).SetVaryByQuery([]));
}
