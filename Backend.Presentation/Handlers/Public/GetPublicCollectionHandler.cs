using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Public;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Public;

/// <summary>Handles GET /public/collection — returns every published slide, grouped by group and box.</summary>
public static class GetPublicCollectionHandler
{
    public static async Task<Ok<PublicCollectionResponse>> HandleAsync([FromServices] ISlideService service) =>
        TypedResults.Ok(PublicCollectionMapper.ToCollection(await service.ListPublishedAsync()));
}
