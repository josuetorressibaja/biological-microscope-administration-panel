using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Usage;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Usage;

/// <summary>Handles POST /public/usage — counts that an image was opened in the microscope.</summary>
public static class RecordImageOpenedHandler
{
    public static async Task<Results<NoContent, NotFound>> HandleAsync(
        [FromBody] ImageOpenedRequest request, [FromServices] IUsageService usage) =>
        await usage.RecordImageOpenedAsync(request.ImageId, request.IsFirst) ? TypedResults.NoContent() : TypedResults.NotFound();
}
