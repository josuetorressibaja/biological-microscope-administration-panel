using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Usage;

/// <summary>Handles GET /usage?days=30 — how much the published slides are used.</summary>
public static class GetUsageHandler
{
    public const int MaxDays = 365;

    public static async Task<Results<Ok<UsageReport>, BadRequest<ErrorResponse>>> HandleAsync(
        [FromServices] IUsageService usage, [FromQuery] int days = 30) =>
        days is >= 1 and <= MaxDays
            ? TypedResults.Ok(await usage.GetReportAsync(days))
            : TypedResults.BadRequest(new ErrorResponse([new ValidationError("Days", $"Days must be between 1 and {MaxDays}.")]));
}
