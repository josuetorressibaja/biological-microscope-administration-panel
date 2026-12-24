using System.Net;
using System.Net.Http.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Live;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Tests.Unit;

/// <summary>A class from both sides, with the server and the JavaScript replaced by fakes.</summary>
public class LiveClassTests : BunitContext
{
    private sealed class FakeClassroom : IClassroom
    {
        public ClassState? State { get; set; }
        public bool IsOffline { get; set; }
        public List<ClassView> Shown { get; } = [];
        public string? EnteredWithKey { get; private set; }
        public bool HasEnded { get; private set; }

        public event Func<ClassState, Task>? StateChanged;
        public event Func<Task>? Reconnecting;
        public event Func<Task>? Reconnected;
        public event Func<Task>? Closed;

        public Task StartAsync() => IsOffline ? Task.FromException(new HttpRequestException()) : Task.CompletedTask;
        public Task<ClassState?> JoinAsync(string code) => Task.FromResult(State);
        public Task<ClassState?> HostAsync(string code, string hostKey)
        {
            EnteredWithKey = hostKey;
            return Task.FromResult(State);
        }
        public Task ShowAsync(ClassView view) { Shown.Add(view); return Task.CompletedTask; }
        public Task EndAsync() { HasEnded = true; return Task.CompletedTask; }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public Task TellAsync(Func<ClassState, ClassState> change)
        {
            State = change(State!) with { Version = State!.Version + 1 };
            return StateChanged!(State);
        }
        public Task LoseConnectionAsync() => Reconnecting!();
        public Task RecoverConnectionAsync() => Reconnected!();
        public Task CloseAsync() => Closed!();
    }

    private sealed class PublicApi : HttpMessageHandler
    {
        public static ViewerSlide Slide(int id) => new($"L{id}", $"Lámina {id}",
        [
            new(id * 10 + 1, $"/media/{id}1/tiles.dzi", "/t.jpg", 2400, 1800, 10, 0.6,
                [new(1, "Vaina", "Capas de mucílago.", 0.25, 0.5, 0.1), new(2, "Célula", null, 0.75, 0.5, 0.1)]),
            new(id * 10 + 2, $"/media/{id}2/tiles.dzi", "/t.jpg", 2400, 1800, 40, 0.15),
        ], id);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            object? body = path.EndsWith("collection")
                ? new SlideCollection([new("Bacterias", [new([new(1, "L1", "Lámina 1", "/t.jpg"), new(2, "L2", "Lámina 2", "/t.jpg"), new(3, "L3", "Vacía", null)])])])
                : int.Parse(path.Split('/').Last()) is var id and < 9 ? Slide(id) : null;
            return Task.FromResult(body is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body, body.GetType()) });
        }
    }

    private static readonly ClassView Beginning = new(1, null, 0.5, 0.5, 1, null, false);

    private readonly FakeClassroom _classroom = new() { State = new(1, Beginning, true, 0, false) };
    private readonly BunitJSInterop _viewer;
    private readonly BunitJSModuleInterop _page;

    public LiveClassTests()
    {
        var module = JSInterop.SetupModule("./microscope/viewer.js");
        module.Setup<bool>("canGoFullscreen").SetResult(true);
        module.SetupVoid("reportOpened", _ => true).SetVoidResult();
        _viewer = module.SetupModule("create", _ => true);
        _viewer.Setup<bool>("open", _ => true).SetResult(true);
        foreach (var name in new[] { "setTapping", "setLocked", "moveTo", "focusOn", "dispose" })
            _viewer.SetupVoid(name, _ => true).SetVoidResult();
        _page = JSInterop.SetupModule("./microscope/classroom.js");
        Services.AddSingleton<IClassroom>(_classroom);
        Services.AddSingleton(new HttpClient(new PublicApi()) { BaseAddress = new Uri("http://localhost/") });
    }

    private IRenderedComponent<LiveClass> Enter(string? hostKey = null)
    {
        _page.Setup<string?>("takeHostKey", _ => true).SetResult(hostKey);
        return Render<LiveClass>(p => p.Add(c => c.Code, "ABC234"));
    }

    private object?[] Last(string function) => _viewer.Invocations[function].Last().Arguments.ToArray();

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<LiveClass> page, string text) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == text);

    private static Task LookAsync(IRenderedComponent<LiveClass> page, Viewport view) =>
        page.InvokeAsync(() => page.FindComponent<MicroscopeViewer>().Instance.OnViewChanged(view));

    /// <summary>Views are sent at intervals and without rendering, so bUnit can't tell when to look again.</summary>
    private static async Task EventuallyAsync(Action assertion)
    {
        for (var attempt = 0; ; attempt++)
        {
            try { assertion(); return; }
            catch (Xunit.Sdk.XunitException) when (attempt < 100) { await Task.Delay(20); }
        }
    }

    [Fact]
    public async Task Student_FollowsTheTeacher_AcrossImagesAndSlides()
    {
        var page = Enter();
        Assert.Equal(["/media/11/tiles.dzi", 1200.0, 900.0, 1.0], Last("open"));
        Assert.Equal([true], Last("setLocked"));
        Assert.True(Button(page, "40x").HasAttribute("disabled"));

        await _classroom.TellAsync(s => s with { View = new(1, 11, 0.25, 0.5, 4, null, false) });
        Assert.Equal([600.0, 900.0, 4.0], Last("moveTo"));

        await _classroom.TellAsync(s => s with { View = new(1, 12, 0.5, 0.5, 2, null, false) });
        Assert.Equal(["/media/12/tiles.dzi", 1200.0, 900.0, 2.0], Last("open"));

        await _classroom.TellAsync(s => s with { View = new(2, 22, 0.5, 0.5, 1, null, false) });
        page.WaitForAssertion(() => Assert.Equal("/media/22/tiles.dzi", Last("open")[0]));
        Assert.Contains("Lámina 2", page.Find("h1").TextContent);
    }

    [Fact]
    public async Task Student_SeesTheStructureBeingPointedOut()
    {
        var page = Enter();
        await LookAsync(page, new Viewport(1200, 900, 2, 1200, 900));

        await _classroom.TellAsync(s => s with { View = new(1, 11, 0.5, 0.5, 1, "Vaina", false) });
        Assert.Equal("Vaina", page.Find(".mark-label").TextContent);
        Assert.Contains("Capas de mucílago.", page.Find(".stage-note").TextContent);

        await _classroom.TellAsync(s => s with { View = s.View with { Structure = null, ShowNames = true } });
        Assert.Equal(2, page.FindAll(".mark-label").Count);
    }

    [Fact]
    public async Task Student_CanExplore_AndComeBack()
    {
        var page = Enter();

        Button(page, "Explorar por mi cuenta").Click();
        Assert.Equal([false], Last("setLocked"));
        Assert.False(Button(page, "40x").HasAttribute("disabled"));
        await _classroom.TellAsync(s => s with { View = new(2, 21, 0.1, 0.5, 5, null, false) });
        Assert.Contains("Lámina 1", page.Find("h1").TextContent);

        Button(page, "Volver a la clase").Click();
        page.WaitForAssertion(() => Assert.Equal("/media/21/tiles.dzi", Last("open")[0]));
        Assert.Equal([true], Last("setLocked"));
    }

    [Fact]
    public async Task OldNews_IsIgnored()
    {
        Enter();
        await _classroom.TellAsync(s => s with { View = new(1, 11, 0.25, 0.5, 4, null, false) });
        var moves = _viewer.Invocations["moveTo"].Count;

        _classroom.State = _classroom.State! with { Version = 0 };
        await _classroom.TellAsync(s => s with { View = new(1, 11, 0.9, 0.9, 1, null, false) });

        Assert.Equal(moves, _viewer.Invocations["moveTo"].Count);
    }

    [Fact]
    public async Task Slide_ThatCannotBeOpened_IsExplained()
    {
        var page = Enter();
        await _classroom.TellAsync(s => s with { View = new(9, null, 0.5, 0.5, 1, null, false) });
        page.WaitForAssertion(() => Assert.Contains("No se pudo abrir la lámina", page.Find(".class-panel").TextContent));
    }

    [Fact]
    public async Task Teacher_ShowsWhatIsOnTheStage()
    {
        var page = Enter("llave");
        Assert.Equal("llave", _classroom.EnteredWithKey);
        Assert.Empty(_viewer.Invocations["setLocked"]);

        await LookAsync(page, new Viewport(600, 900, 0.5, 1200, 900));
        Assert.Equal(new ClassView(1, 11, 0.25, 0.5, 4, null, false), _classroom.Shown.Last());

        Button(page, "Mostrar nombres").Click();
        await EventuallyAsync(() => Assert.True(_classroom.Shown.Last().ShowNames));
    }

    [Fact]
    public async Task Teacher_InAPracticeQuestion_DoesNotGiveTheAnswerAway()
    {
        var page = Enter("llave");
        Button(page, "Mostrar nombres").Click();
        Button(page, "Practicar").Click();
        await LookAsync(page, new Viewport(1200, 900, 2, 1200, 900));
        await EventuallyAsync(() => Assert.Equal((null, false), (_classroom.Shown.Last().Structure, _classroom.Shown.Last().ShowNames)));

        Button(page, "Mostrar respuesta").Click();
        await EventuallyAsync(() => Assert.NotNull(_classroom.Shown.Last().Structure));
    }

    [Fact]
    public async Task Teacher_ChangesSlide()
    {
        var page = Enter("llave");
        Assert.Equal(2, page.FindAll("option").Count); // The one without images can't be shown.

        page.Find("select").Change("2");
        page.WaitForAssertion(() => Assert.Equal("/media/21/tiles.dzi", Last("open")[0]));
        await LookAsync(page, new Viewport(1200, 900, 2, 1200, 900));

        await EventuallyAsync(() => Assert.Equal((2, 21), (_classroom.Shown.Last().SlideId, _classroom.Shown.Last().ImageId)));
    }

    [Fact]
    public void Teacher_AfterReloading_ContinuesWhereTheClassWas()
    {
        _classroom.State = new(8, new(2, 22, 0.25, 0.5, 3, null, false), false, 4, false);
        var page = Enter("llave");
        Assert.Equal(["/media/22/tiles.dzi", 600.0, 900.0, 3.0], Last("open"));
        Assert.Contains("4 estudiantes conectados", page.Find(".class-panel").TextContent);
    }

    [Fact]
    public void Teacher_EndsTheClass_AfterConfirming()
    {
        var page = Enter("llave");
        Button(page, "Terminar clase").Click();
        Assert.False(_classroom.HasEnded);

        Button(page, "Sí, terminar para todos").Click();
        Assert.True(_classroom.HasEnded);
        Assert.Contains("La clase terminó", page.Markup);
    }

    [Fact]
    public async Task LostConnection_IsShown_AndTheTeacherSendsTheLastViewAgain()
    {
        var page = Enter("llave");
        await LookAsync(page, new Viewport(600, 900, 0.5, 1200, 900));
        await Task.Delay(150);
        var sent = _classroom.Shown.Count;

        await _classroom.LoseConnectionAsync();
        Assert.Contains("Se perdió la conexión", page.Markup);
        await _classroom.RecoverConnectionAsync();

        Assert.DoesNotContain("Se perdió la conexión", page.Markup);
        Assert.Equal(sent + 1, _classroom.Shown.Count);
    }

    [Fact]
    public async Task WaysOut_AreExplained()
    {
        var page = Enter();
        await _classroom.TellAsync(s => s with { HasEnded = true });
        Assert.Contains("La clase terminó", page.Markup);

        _classroom.State = null;
        await _classroom.LoseConnectionAsync();
        await _classroom.RecoverConnectionAsync();
        Assert.Contains("La clase terminó", page.Markup);
        Assert.Contains("No hay ninguna clase", Enter().Markup);

        _classroom.IsOffline = true;
        var offline = Enter();
        Assert.Contains("No se pudo entrar", offline.Markup);
        (_classroom.IsOffline, _classroom.State) = (false, new(1, Beginning, true, 1, false));
        Button(offline, "Intentar de nuevo").Click();
        Assert.Contains("Lámina 1", offline.Markup);
        await _classroom.CloseAsync();
        Assert.Contains("No se pudo entrar", offline.Markup);
    }
}
