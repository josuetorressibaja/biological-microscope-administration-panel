using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.LiveClasses;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.LiveClasses;

/// <summary>Handles POST /classes — starts a live class on a published slide.</summary>
public static class StartClassHandler
{
    public static async Task<Results<Ok<StartClassResponse>, NotFound<string>, ProblemHttpResult>> HandleAsync(
        [FromBody] StartClassRequest request,
        [FromServices] ISlideService slides,
        [FromServices] ILiveClassService classes,
        [FromServices] IUsageService usage)
    {
        // Students are anonymous, so they could not see a draft.
        if (await slides.FindPublishedByIdAsync(request.SlideId) is null)
            return TypedResults.NotFound($"Published slide {request.SlideId} not found.");

        if (classes.Start(request.SlideId) is not { } started)
            return TypedResults.Problem("Too many classes in progress.", statusCode: StatusCodes.Status503ServiceUnavailable);

        await usage.RecordClassStartedAsync(request.SlideId);
        return TypedResults.Ok(new StartClassResponse(started.Code, started.HostKey));
    }
}
