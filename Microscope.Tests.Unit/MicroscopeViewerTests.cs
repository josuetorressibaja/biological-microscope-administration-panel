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
    private readonly JSRuntimeInvocationHandler _opened;

    public MicroscopeViewerTests()
    {
        var module = JSInterop.SetupModule("./microscope/viewer.js");
        module.Setup<bool>("canGoFullscreen").SetResult(true);
        _opened = module.SetupVoid("reportOpened", _ => true).SetVoidResult();
        _viewer = module.SetupModule("create", _ => true);
        _viewer.Setup<bool>("open", _ => true).SetResult(true);
        _viewer.SetupVoid("setTapping", _ => true).SetVoidResult();
        _viewer.SetupVoid("focusOn", _ => true).SetVoidResult();
    }

    private static readonly ViewerSlide AnnotatedSlide = Slide with
    {
        Images =
        [
            Slide.Images[0],
            Slide.Images[1] with
            {
                Annotations = [new(1, "Vaina", "Capas de mucílago.", 0.25, 0.5, 0.1), new(2, "Vaina", null, 0.75, 0.5, 0.1)],
            },
        ],
    };

    private IRenderedComponent<MicroscopeViewer> RenderAnnotated(string query = "")
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("laminas/1" + query);
        return Render<MicroscopeViewer>(p => p.Add(v => v.Slide, AnnotatedSlide));
    }

    private static Task ShowWholeFieldAsync(IRenderedComponent<MicroscopeViewer> viewer) =>
        viewer.InvokeAsync(() => viewer.Instance.OnViewChanged(new Viewport(1200, 900, 2, 1200, 900)));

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

        await viewer.InvokeAsync(() => viewer.Instance.OnTap(1000, 900));
        await viewer.InvokeAsync(() => viewer.Instance.OnTap(1100, 900));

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

    [Fact]
    public void WithoutAnnotations_ThereAreNoLessons() =>
        Assert.DoesNotContain("Estructuras", RenderViewer().Markup);

    [Fact]
    public async Task ShowNames_MarksTheStructures_AndExplainsTheOneSelected()
    {
        var viewer = RenderAnnotated("?obj=40");
        await ShowWholeFieldAsync(viewer);

        Button(viewer, "Mostrar nombres").Click();
        var labels = viewer.FindAll(".mark-label");
        Assert.Equal(2, labels.Count);

        labels[1].Click();
        Assert.Contains("Capas de mucílago.", viewer.Find(".stage-note").TextContent);
    }

    [Fact]
    public void ShowNames_OnAnImageWithoutThem_SaysWhereTheyAre()
    {
        var viewer = RenderAnnotated("?obj=10");
        Button(viewer, "Mostrar nombres").Click();
        Assert.Contains("Hay en: 40x", viewer.Markup.ReplaceLineEndings(" ").Replace("  ", ""));
    }

    [Fact]
    public async Task Tour_OpensTheImage_AndPointsAtTheStructure()
    {
        var viewer = RenderAnnotated("?obj=10");

        Button(viewer, "Recorrido guiado").Click();
        await ShowWholeFieldAsync(viewer);

        Assert.Equal("/media/2/tiles.dzi", LastOpened()[0]);
        Assert.Equal([600.0, 900.0, 240.0], _viewer.Invocations["focusOn"].Last().Arguments);
        Assert.Contains("Capas de mucílago.", viewer.Find(".lesson").TextContent);
        Assert.Equal(2, viewer.FindAll(".mark").Count);

        Button(viewer, "Terminar").Click();
        Assert.Empty(viewer.FindAll(".lesson"));
        Assert.Empty(viewer.FindAll(".mark"));
    }

    [Fact]
    public async Task Practice_HidesTheAnswerUntilItIsFound()
    {
        var viewer = RenderAnnotated("?obj=40");
        Button(viewer, "Mostrar nombres").Click();
        Button(viewer, "Practicar").Click();
        await ShowWholeFieldAsync(viewer);

        Assert.Contains("Señale: Vaina", viewer.Find(".lesson").TextContent);
        Assert.Empty(viewer.FindAll(".mark"));
        Assert.True(Button(viewer, "10x").HasAttribute("disabled"));

        await viewer.InvokeAsync(() => viewer.Instance.OnTap(1200, 100));
        Assert.Contains("Pruebe en otro lugar", viewer.Find(".lesson .wrong").TextContent);

        await viewer.InvokeAsync(() => viewer.Instance.OnTap(1800, 900));
        Assert.Contains("¡Correcto!", viewer.Find(".lesson .right").TextContent);
        Assert.Equal(2, viewer.FindAll(".mark").Count);

        Button(viewer, "Ver resultado").Click();
        Assert.Contains("0 de 1 al primer intento", viewer.Find(".lesson").TextContent);
    }

    [Fact]
    public async Task Practice_GivingUp_MarksTheAnswerOnTheImage()
    {
        var viewer = RenderAnnotated("?obj=40");
        Button(viewer, "Practicar").Click();
        await ShowWholeFieldAsync(viewer);

        Button(viewer, "Mostrar respuesta").Click();

        Assert.Equal(2, viewer.FindAll(".mark").Count);
        Assert.Contains("Está marcado en la imagen", viewer.Find(".lesson").TextContent);
    }

    [Fact]
    public void OpenedImages_AreReported_AndOnlyTheFirstOpensTheSlide()
    {
        var viewer = RenderViewer();
        Button(viewer, "40x").Click();
        Button(viewer, "40x").Click();

        Assert.Equal([(1, true), (2, false)],
            _opened.Invocations.Select(i => ((int)i.Arguments[0]!, (bool)i.Arguments[1]!)));
    }

    [Fact]
    public void ImageThatFailsToLoad_IsNotReported()
    {
        _viewer.Setup<bool>("open", _ => true).SetResult(false);

        RenderViewer();

        Assert.Empty(_opened.Invocations);
    }
}
