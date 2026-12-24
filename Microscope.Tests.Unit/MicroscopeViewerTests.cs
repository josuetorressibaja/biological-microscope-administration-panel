using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Tests.Unit;

/// <summary>The viewer's controls, with the JavaScript side replaced by a fake.</summary>
public class MicroscopeViewerTests : BunitContext
{
    private static readonly ViewerSlide Slide = new("1TB01", "Gloeocapsa",
    [
        new(1, "/media/1/tiles.dzi", "/media/1/thumbnail.jpg", 2400, 1800, 10, 0.6),
        new(2, "/media/2/tiles.dzi", "/media/2/thumbnail.jpg", 2400, 1800, 40, 0.15),
        new(3, "/media/3/tiles.dzi", "/media/3/thumbnail.jpg", 2400, 1800, null, null),
    ]);

    private readonly BunitJSInterop _viewer;

    public MicroscopeViewerTests()
    {
        var module = JSInterop.SetupModule("./microscope/viewer.js");
        module.Setup<bool>("canGoFullscreen").SetResult(true);
        _viewer = module.SetupModule("create", _ => true);
        _viewer.Setup<bool>("open", _ => true).SetResult(true);
        _viewer.SetupVoid("setMeasuring", _ => true).SetVoidResult();
    }

    private IRenderedComponent<MicroscopeViewer> RenderViewer(string query = "")
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("laminas/1" + query);
        return Render<MicroscopeViewer>(p => p.Add(v => v.Slide, Slide));
    }

    private object?[] LastOpened() => _viewer.Invocations["open"].Last().Arguments.ToArray();

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<MicroscopeViewer> viewer, string text) =>
        viewer.FindAll("button").Single(b => b.TextContent.Trim() == text);

    [Fact]
    public void Start_ShowsTheLowestObjective_AndDisablesTheMissingOnes()
    {
        var viewer = RenderViewer();

        Assert.Equal(["/media/1/tiles.dzi", 1200.0, 900.0, 1.0], LastOpened());
        Assert.Equal("true", Button(viewer, "10x").GetAttribute("aria-pressed"));
        Assert.True(Button(viewer, "4x").HasAttribute("disabled"));
        Assert.True(Button(viewer, "100x").HasAttribute("disabled"));
        Assert.Single(viewer.FindAll(".other-images button"));
    }

    [Fact]
    public void SharedLink_OpensThatExactView()
    {
        RenderViewer("?obj=40&x=0.25&y=0.5&z=3");
        Assert.Equal(["/media/2/tiles.dzi", 600.0, 900.0, 3.0], LastOpened());
    }

    [Fact]
    public void SharedLink_ToAnImageThatNoLongerExists_StartsFromTheBeginning()
    {
        RenderViewer("?obj=100&x=0.1&y=0.1&z=9");
        Assert.Equal(["/media/1/tiles.dzi", 1200.0, 900.0, 1.0], LastOpened());
    }

    [Fact]
    public async Task ChangingObjective_KeepsTheSpotBeingViewed()
    {
        var viewer = RenderViewer();
        await viewer.InvokeAsync(() => viewer.Instance.OnViewChanged(new Viewport(1300, 900, 1, 800, 600)));

        Button(viewer, "40x").Click();

        Assert.Equal(["/media/2/tiles.dzi", 1600.0, 900.0, 1.0], LastOpened());
        Assert.Empty(viewer.FindAll(".stage-message"));
    }

    [Fact]
    public async Task ChangingObjective_WhenTheSpotIsNotCovered_TellsTheUser()
    {
        var viewer = RenderViewer();
        await viewer.InvokeAsync(() => viewer.Instance.OnViewChanged(new Viewport(2300, 900, 1, 800, 600)));

        Button(viewer, "40x").Click();

        Assert.Contains("queda fuera", viewer.Find(".stage-message").TextContent);
    }

    [Fact]
    public async Task View_ShowsScaleBarAndFieldWidth()
    {
        var viewer = RenderViewer();
        await viewer.InvokeAsync(() => viewer.Instance.OnViewChanged(new Viewport(1200, 900, 2, 1000, 700)));

        Assert.Equal("100 µm", viewer.Find(".scale-bar").TextContent);
        Assert.Contains("1,2 mm", viewer.Find(".reading").TextContent);
    }

    [Fact]
    public async Task Ruler_MeasuresBetweenTwoPoints()
    {
        var viewer = RenderViewer();
        await viewer.InvokeAsync(() => viewer.Instance.OnViewChanged(new Viewport(1200, 900, 1, 1000, 700)));
        Button(viewer, "Regla").Click();

        await viewer.InvokeAsync(() => viewer.Instance.OnMeasurePoint(1000, 900));
        await viewer.InvokeAsync(() => viewer.Instance.OnMeasurePoint(1100, 900));

        Assert.Equal("60 µm", viewer.Find(".ruler-label").TextContent);
    }

    [Fact]
    public async Task UncalibratedImage_HasNoScaleNorRuler()
    {
        var viewer = RenderViewer("?img=3");
        await viewer.InvokeAsync(() => viewer.Instance.OnViewChanged(new Viewport(1200, 900, 1, 1000, 700)));

        Assert.Empty(viewer.FindAll(".scale-bar"));
        Assert.True(Button(viewer, "Regla").HasAttribute("disabled"));
        Assert.Contains("no está calibrada", viewer.Find(".reading").TextContent);
    }

    [Fact]
    public void FocusPractice_BlursTheImage_UntilItIsFocusedAgain()
    {
        var viewer = RenderViewer();
        Assert.Contains("--blur:0px", viewer.Find(".microscope").GetAttribute("style"));

        Button(viewer, "Practicar enfoque").Click();
        Assert.DoesNotContain("--blur:0px", viewer.Find(".microscope").GetAttribute("style"));

        Button(viewer, "Enfocar").Click();
        Assert.Contains("--blur:0px", viewer.Find(".microscope").GetAttribute("style"));
    }

    [Fact]
    public void ImageThatCannotBeLoaded_ShowsAMessage()
    {
        _viewer.Setup<bool>("open", _ => true).SetResult(false);
        Assert.Contains("No se pudo cargar", RenderViewer().Find(".stage-message").TextContent);
    }
}
