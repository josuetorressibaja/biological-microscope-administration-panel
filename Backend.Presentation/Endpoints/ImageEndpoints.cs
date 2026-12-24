using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Annotations;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Images;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Endpoints;

/// <summary>Maps all endpoints related to images and their annotations.</summary>
public static class ImageEndpoints
{
    public static IEndpointRouteBuilder MapImageEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapPost("/slides/{id}/images", UploadImageHandler.HandleAsync)
            .DisableAntiforgery()
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapGet("/slides/{id}/images", ListImagesBySlideHandler.HandleAsync);
        builder.MapPut("/images/{id}", UpdateImageOrderHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapPut("/images/{id}/calibration", UpdateImageCalibrationHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapPost("/images/{id}/reprocess", ReprocessImageHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapDelete("/images/{id}", DeleteImageHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        builder.MapGet("/images/{id}/annotations", ListAnnotationsHandler.HandleAsync);
        builder.MapPut("/images/{id}/annotations", ReplaceAnnotationsHandler.HandleAsync)
            .RequireAuthorization(AuthPolicies.CanEdit);
        return builder;
    }
}
