using UCR.EB.BioMicroscopeAdmin.Microscope.Client;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Tests.Unit;

public class OpticsTests
{
    private static ViewerImage Image(int id, int? objective, double? micronsPerPixel, int width = 2000, int height = 1000) =>
        new(id, $"/media/{id}/tiles.dzi", $"/media/{id}/thumbnail.jpg", width, height, objective, micronsPerPixel);

    [Theory]
    [InlineData(0.253, "0,25 µm")]
    [InlineData(5, "5 µm")]
    [InlineData(42.37, "42,4 µm")]
    [InlineData(999, "999 µm")]
    [InlineData(1500, "1,5 mm")]
    public void Length_IsShownWithAReadableUnit(double microns, string expected) =>
        Assert.Equal(expected, Length.Format(microns));

    [Theory]
    [InlineData(1.5, 200, 133.3)] // 240 µm fit: the bar is 200 µm
    [InlineData(0.15, 20, 133.3)] // 24 µm fit
    [InlineData(0.4, 50, 125)]    // 64 µm fit
    [InlineData(0.01, 1, 100)]    // 1.6 µm fit
    public void ScaleBar_IsTheLongestRoundLengthThatFits(double micronsPerPixel, double microns, double width)
    {
        var bar = ScaleBar.Fit(micronsPerPixel, 160);

        Assert.Equal(microns, bar.Microns, 6);
        Assert.Equal(width, bar.Width, 1);
    }

    [Fact]
    public void Stage_ChangingObjective_KeepsTheSameSpotOfTheSpecimen()
    {
        // 100 px right of the center at 0.6 µm/px are 60 µm: 400 px at 0.15 µm/px.
        var (position, reached) = Stage.Move(Image(1, 10, 0.6), new Point(1100, 500), Image(2, 40, 0.15));

        Assert.Equal(new Point(1400, 500), position);
        Assert.True(reached);
    }

    [Fact]
    public void Stage_SpotOutsideTheNewImage_StopsAtTheEdgeAndSaysSo()
    {
        var (position, reached) = Stage.Move(Image(1, 10, 0.6), new Point(1900, 500), Image(2, 40, 0.15));

        Assert.Equal(new Point(2000, 500), position);
        Assert.False(reached);
    }

    [Fact]
    public void Stage_WithoutCalibration_KeepsTheRelativePosition()
    {
        var (position, _) = Stage.Move(Image(1, 10, null), new Point(500, 250), Image(2, 40, 0.15, 800, 400));
        Assert.Equal(new Point(200, 100), position);
    }

    [Fact]
    public void Viewport_ConvertsImagePositionsToTheScreen()
    {
        var view = new Viewport(1000, 500, Scale: 2, Width: 800, Height: 600);
        Assert.Equal(new Point(450, 300), view.ToScreen(new Point(1100, 500)));
    }

    [Fact]
    public void Focus_StartsSharp_AndBlursMoreWithHigherObjectives()
    {
        var focus = new Focus();
        Assert.Equal(0, focus.Blur(40));

        focus.Coarse = 6;

        Assert.True(focus.Blur(4) < focus.Blur(10));
        Assert.True(focus.Blur(10) < focus.Blur(40));
        Assert.True(focus.Blur(40) < focus.Blur(100));
    }

    [Fact]
    public void Focus_Lost_CanAlwaysBeFoundWithBothKnobs()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var focus = new Focus();
            focus.Lose(new Random(seed));
            Assert.True(focus.Blur(4) > 3);

            focus.Coarse = Math.Round(focus.Plane);
            focus.Fine = Math.Round(focus.Plane - focus.Coarse, 1);

            Assert.InRange(focus.Coarse, -Focus.CoarseRange, Focus.CoarseRange);
            Assert.Equal(0, focus.Blur(100));
        }
    }

    [Fact]
    public void ViewLink_RoundTrips()
    {
        var link = new ViewLink(40, null, 0.25, 0.7512, 3.5);
        Assert.Equal(link, ViewLink.Parse("https://site/laminas/1" + link.ToQuery()));
    }

    [Theory]
    [InlineData("https://site/laminas/1")]
    [InlineData("https://site/laminas/1?obj=abc&x=NaN&y=&z=-3")]
    [InlineData("https://site/laminas/1?x&obj=-4#x=0.1")]
    public void ViewLink_MissingOrMalformed_IsTheDefaultView(string uri) =>
        Assert.Equal(ViewLink.Default, ViewLink.Parse(uri));

    [Fact]
    public void ViewLink_OutOfRange_IsClamped()
    {
        var link = ViewLink.Parse("?x=7&y=0.5&z=99999");
        Assert.Equal((1, ViewLink.MaxZoom), (link.X, link.Zoom));
    }

    [Fact]
    public void Revolver_TakesTheFirstImageOfEachObjective_AndListsTheRest()
    {
        var revolver = new Revolver([Image(1, 40, 0.15), Image(2, 10, 0.6), Image(3, 40, 0.15), Image(4, null, null)]);

        Assert.Equal(1, revolver.At(40)!.Id);
        Assert.Null(revolver.At(100));
        Assert.Equal([3, 4], revolver.Others.Select(i => i.Id));
    }

    [Fact]
    public void Revolver_FindsTheImageOfALink()
    {
        var revolver = new Revolver([Image(1, 40, 0.15), Image(2, 10, 0.6), Image(3, 40, 0.15)]);

        Assert.Equal(1, revolver.Find(ViewLink.Parse("?obj=40"))!.Id);
        Assert.Equal(3, revolver.Find(ViewLink.Parse("?img=3"))!.Id);
        Assert.Equal(2, revolver.Find(ViewLink.Default)!.Id); // lowest objective
        Assert.Equal(2, revolver.Find(ViewLink.Parse("?obj=100"))!.Id);
        Assert.Null(new Revolver([]).Find(ViewLink.Default));
    }

    [Fact]
    public void Revolver_LinksByObjective_ExceptForOtherImages()
    {
        var images = new[] { Image(1, 40, 0.15), Image(3, 40, 0.15) };
        var revolver = new Revolver(images);

        Assert.StartsWith("?obj=40&x=0.5&y=0.5", revolver.LinkTo(images[0], new Point(1000, 500), 1).ToQuery());
        Assert.StartsWith("?img=3&", revolver.LinkTo(images[1], new Point(1000, 500), 1).ToQuery());
    }
}
