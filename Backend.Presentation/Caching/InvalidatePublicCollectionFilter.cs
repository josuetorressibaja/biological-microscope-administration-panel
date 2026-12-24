using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Caching;

/// <summary>Clears the public API's cache after any catalog write, so edits show up in the microscope at once.</summary>
public sealed class InvalidatePublicCollectionFilter(IOutputCacheStore cache) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);

        // Not tied to the request's cancellation: the write already happened even if the client left.
        if (!HttpMethods.IsGet(context.HttpContext.Request.Method))
            await cache.EvictByTagAsync(PublicCollectionCache.Tag, CancellationToken.None);

        return result;
    }
}
