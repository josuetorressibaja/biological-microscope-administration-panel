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
            slide.Images
                .OrderBy(i => i.Order.Value)
                .Select(i => new PublicImageResponse(i.Id, i.FileUrl.Value, i.Objective?.Value, i.MicronsPerPixel?.Value))
                .ToList());

    private static PublicBoxResponse ToBox(Box box, IEnumerable<Slide> slides) =>
        new(box.Id, box.Number.Value, box.Name.Value,
            slides.Select(ToSummary).OrderBy(s => s.Code, StringComparer.OrdinalIgnoreCase).ToList());

    private static PublicSlideSummaryResponse ToSummary(Slide slide) =>
        new(slide.Id, slide.Code.Value, slide.Name.Value, slide.Stain?.Value,
            slide.Images.MinBy(i => i.Order.Value)?.FileUrl.Value,
            slide.Images.Where(i => i.Objective is not null).Select(i => i.Objective!.Value).Distinct().Order().ToList());
}
