using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Public;
using UCR.EB.BioMicroscopeAdmin.Microscope.Web.Catalog;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Tests.Unit;

public class CatalogFilterTests
{
    private static PublicSlideSummaryResponse Slide(int id, string code, string name, string? stain = null) =>
        new(id, code, name, stain, null, []);

    private static readonly PublicCollectionResponse Collection = new(
    [
        new(1, "Bacterias",
        [
            new(1, 1, "Cianobacterias", [Slide(1, "1TB01", "Gloeocapsa"), Slide(2, "1TB02", "Nostoc")]),
            new(2, 2, "Bacterias Gram", [Slide(3, "2TB01", "Staphylococcus", "Gram")]),
        ]),
        new(2, "Tejidos", [new(3, 6, "Cortes histológicos", [Slide(4, "6TV01", "Tallo de monocotiledónea", "Safranina")])]),
    ]);

    private static IEnumerable<int> Find(string? text = null, string? stain = null, int? groupId = null) =>
        new CatalogFilter(text, stain, groupId).Apply(Collection).SelectMany(g => g.Boxes).SelectMany(b => b.Slides).Select(s => s.Id);

    [Fact]
    public void Empty_KeepsEverything() => Assert.Equal([1, 2, 3, 4], Find());

    [Theory]
    [InlineData("nostoc", new[] { 2 })]
    [InlineData("  1tb  ", new[] { 1, 2 })]
    [InlineData("monocotiledonea", new[] { 4 })]
    [InlineData("HISTOLÓGICOS tallo", new[] { 4 })]
    [InlineData("nostoc gram", new int[0])]
    public void Text_IgnoresCaseAndAccents_AndNeedsEveryWord(string text, int[] expected) => Assert.Equal(expected, Find(text));

    [Fact]
    public void Criteria_AreCombined()
    {
        Assert.Equal([3], Find(stain: "Gram"));
        Assert.Equal([1, 2, 3], Find(groupId: 1));
        Assert.Empty(Find(stain: "Gram", groupId: 2));
    }

    [Fact]
    public void BoxesAndGroupsWithoutMatches_AreLeftOut()
    {
        var group = Assert.Single(new CatalogFilter("nostoc", null, null).Apply(Collection));
        Assert.Single(group.Boxes);
    }
}
