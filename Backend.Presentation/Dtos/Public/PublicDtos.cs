using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Annotations;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Public;

/// <summary>The published collection, as a tree. Groups and boxes without published slides are left out.</summary>
public record PublicCollectionResponse(List<PublicGroupResponse> Groups);

public record PublicGroupResponse(int Id, string Name, List<PublicBoxResponse> Boxes);

public record PublicBoxResponse(int Id, int Number, string Name, List<PublicSlideSummaryResponse> Slides);

/// <summary>A slide in the catalog: enough to list, search and filter it. Objectives are sorted and unique.</summary>
public record PublicSlideSummaryResponse(
    int Id, string Code, string Name, string? Stain, string? CoverUrl, List<int> Objectives);

/// <summary>Everything the viewer needs to show one slide.</summary>
public record PublicSlideResponse(
    int Id,
    string Code,
    string Name,
    string? Description,
    string? Observations,
    string? Stain,
    string GroupName,
    string BoxName,
    List<PublicImageResponse> Images);

/// <summary>
/// An image of a slide, ready to be viewed. TilesUrl is a Deep Zoom (DZI) descriptor. Objective and
/// MicronsPerPixel are null when the lab has not set them. Annotations are in the order of the guided tour.
/// </summary>
public record PublicImageResponse(
    int Id, string TilesUrl, string ThumbnailUrl, int Width, int Height, int? Objective, decimal? MicronsPerPixel,
    List<AnnotationResponse> Annotations);
