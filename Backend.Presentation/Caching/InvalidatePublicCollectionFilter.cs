using Microsoft.AspNetCore.Http;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Caching;

/// <summary>Clears the public API's cache after any catalog write, so edits show up in the microscope at once.</summary>
public sealed class InvalidatePublicCollectionFilter(IPublicCollectionCache cache) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);

        if (!HttpMethods.IsGet(context.HttpContext.Request.Method))
            await cache.InvalidateAsync();

        return result;
    }
}
