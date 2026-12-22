using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Public;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Mappers;

/// <summary>Maps published slides (loaded with their images, box and group) to the public API's DTOs.</summary>
public static class PublicCollectionMapper
{
    /// <summary>Arranges published slides as a group → box → slide tree.</summary>
    public static PublicCollectionResponse ToCollection(IEnumerable<Slide> slides) =>
        new(slides
            .GroupBy(s => s.Box.GroupId)
            .Select(byGroup => new PublicGroupResponse(
                byGroup.Key,
                byGroup.First().Box.Group.Name.Value,
                byGroup
                    .GroupBy(s => s.BoxId)
                    .Select(byBox => ToBox(byBox.First().Box, byBox))
                    .OrderBy(b => b.Number).ThenBy(b => b.Id)
                    .ToList()))
            .OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ToList());

    /// <summary>Converts one published slide to the detail used by the viewer.</summary>
    public static PublicSlideResponse ToSlide(Slide slide) =>
        new(slide.Id, slide.Code.Value, slide.Name.Value,
            slide.Description?.Value, slide.Observations?.Value, slide.Stain?.Value,
            slide.Box.Group.Name.Value, slide.Box.Name.Value,
            ReadyImages(slide)
                .Select(i => new PublicImageResponse(i.Id,
                    MediaRoutes.UrlOf(i.Id, MediaRoutes.Tiles), MediaRoutes.UrlOf(i.Id, MediaRoutes.Thumbnail),
                    i.Width!.Value, i.Height!.Value, i.Objective?.Value, i.MicronsPerPixel?.Value,
                    i.Annotations.OrderBy(a => a.Position).Select(AnnotationMapper.ToResponse).ToList()))
                .ToList());

    // Images still being processed, or that failed, have nothing to show yet.
    private static List<Image> ReadyImages(Slide slide) =>
        slide.Images.Where(i => i.Status == ImageStatus.Ready).OrderBy(i => i.Order.Value).ToList();

    private static PublicBoxResponse ToBox(Box box, IEnumerable<Slide> slides) =>
        new(box.Id, box.Number.Value, box.Name.Value,
            slides.Select(ToSummary).OrderBy(s => s.Code, StringComparer.OrdinalIgnoreCase).ToList());

    private static PublicSlideSummaryResponse ToSummary(Slide slide)
    {
        var images = ReadyImages(slide);
        return new(slide.Id, slide.Code.Value, slide.Name.Value, slide.Stain?.Value,
            images.Count > 0 ? MediaRoutes.UrlOf(images[0].Id, MediaRoutes.Thumbnail) : null,
            images.Where(i => i.Objective is not null).Select(i => i.Objective!.Value).Distinct().Order().ToList());
    }
}
