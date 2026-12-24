using System.Globalization;
using System.Text;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Public;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Web.Catalog;

/// <summary>Search of the public collection. Empty criteria match everything.</summary>
public sealed record CatalogFilter(string? Text, string? Stain, int? GroupId)
{
    public bool IsEmpty => string.IsNullOrWhiteSpace(Text) && string.IsNullOrEmpty(Stain) && GroupId is null;

    /// <summary>Keeps the matching slides, and only the boxes and groups that still have any.</summary>
    public List<PublicGroupResponse> Apply(PublicCollectionResponse collection) =>
        collection.Groups
            .Where(g => GroupId is null || g.Id == GroupId)
            .Select(g => g with
            {
                Boxes = g.Boxes
                    .Select(b => b with { Slides = b.Slides.Where(s => Matches(s, b, g)).ToList() })
                    .Where(b => b.Slides.Count > 0)
                    .ToList(),
            })
            .Where(g => g.Boxes.Count > 0)
            .ToList();

    private bool Matches(PublicSlideSummaryResponse slide, PublicBoxResponse box, PublicGroupResponse group)
    {
        if (!string.IsNullOrEmpty(Stain) && !string.Equals(slide.Stain, Stain, StringComparison.OrdinalIgnoreCase)) return false;
        if (string.IsNullOrWhiteSpace(Text)) return true;

        // Every word has to appear somewhere: "nostoc bacterias" finds Nostoc through its group.
        var haystack = Normalize(string.Join(' ', slide.Code, slide.Name, slide.Stain, box.Name, group.Name));
        return Normalize(Text).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(haystack.Contains);
    }

    /// <summary>Lowercase and without accents, so "lamina" finds "Lámina".</summary>
    private static string Normalize(string text)
    {
        var letters = text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(letters).ToLowerInvariant();
    }
}
