using Microsoft.AspNetCore.Http;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Processing;

/// <summary>
/// Wakes the image worker after any catalog write: uploads and retries leave images to process, and
/// deleting an image, slide, box or group leaves files to remove.
/// </summary>
public sealed class WakeImageWorkerFilter(IImageWorkerSignal signal) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);
        if (!HttpMethods.IsGet(context.HttpContext.Request.Method)) signal.Notify();
        return result;
    }
}
