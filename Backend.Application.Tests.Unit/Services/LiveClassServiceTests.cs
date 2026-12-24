using UCR.EB.BioMicroscopeAdmin.Backend.Application.LiveClasses;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services.Implementations;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Tests.Unit.Services;

public class LiveClassServiceTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly Clock _clock = new();
    private readonly LiveClassService _classes;

    public LiveClassServiceTests() => _classes = new LiveClassService(_clock);

    private static ClassView View(double x) => new(1, 2, x, 0.5, 3, null, false);

    [Fact]
    public void Start_GivesEachClassItsOwnReadableCode()
    {
        var codes = Enumerable.Range(0, 50).Select(_ => _classes.Start(1)!.Code).ToList();

        Assert.Equal(50, codes.Distinct().Count());
        Assert.All(codes, code => Assert.Matches("^[A-HJKMNP-Z2-9]{6}$", code));
    }

    [Fact]
    public void OnlyTheHostKey_LeadsTheClass()
    {
        var (code, key) = _classes.Start(7)!;

        Assert.Null(_classes.Host(code, "otra", "c1"));
        Assert.Null(_classes.Show(code, "c1", View(0.1)));
        _classes.Join(code, "c2");
        Assert.Null(_classes.Show(code, "c2", View(0.1)));
        Assert.Null(_classes.End(code, "c2"));
        Assert.Equal(ClassView.StartingAt(7), _classes.Find(code)!.View);

        Assert.NotNull(_classes.Host(code, key, "c1"));
        Assert.Equal(View(0.1), _classes.Show(code, "c1", View(0.1))!.View);
    }

    [Fact]
    public void EveryChange_HasAHigherVersion()
    {
        var (code, key) = _classes.Start(1)!;
        var versions = new[]
        {
            _classes.Host(code, key, "t")!.Version,
            _classes.Join(code, "s")!.Version,
            _classes.Show(code, "t", View(0.2))!.Version,
            _classes.Leave(code, "s")!.Version,
        };
        Assert.Equal(versions.Order().Distinct(), versions);
    }

    [Fact]
    public void Leaving_IsCounted_AndTheHostMayHaveTwoTabs()
    {
        var (code, key) = _classes.Start(1)!;
        _classes.Host(code, key, "t1");
        _classes.Host(code, key, "t2");
        Assert.Equal(1, _classes.Join(code, "s")!.Students);

        Assert.Equal(0, _classes.Leave(code, "s")!.Students);
        Assert.Null(_classes.Leave(code, "s"));
        Assert.True(_classes.Leave(code, "t1")!.HostIsPresent);
        Assert.False(_classes.Leave(code, "t2")!.HostIsPresent);
    }

    [Fact]
    public void End_ClosesTheClass()
    {
        var (code, key) = _classes.Start(1)!;
        _classes.Host(code, key, "t");

        Assert.True(_classes.End(code, "t")!.HasEnded);
        Assert.Null(_classes.Find(code));
        Assert.Null(_classes.Join(code, "s"));
    }

    [Fact]
    public void AClass_OutlivesItsHostForAWhile_AndNeverExpiresWithThemInIt()
    {
        var (code, key) = _classes.Start(1)!;
        _classes.Host(code, key, "t");
        _clock.Now += TimeSpan.FromHours(3);
        Assert.NotNull(_classes.Find(code));

        _classes.Leave(code, "t");
        _clock.Now += LiveClassService.HostTimeout;
        Assert.NotNull(_classes.Find(code));
        _clock.Now += TimeSpan.FromSeconds(1);
        Assert.Null(_classes.Find(code));
    }

    [Fact]
    public void Start_WhenFull_WaitsForAbandonedClasses()
    {
        for (var i = 0; i < LiveClassService.MaxClasses; i++) Assert.NotNull(_classes.Start(1));
        Assert.Null(_classes.Start(1));

        _clock.Now += LiveClassService.HostTimeout + TimeSpan.FromSeconds(1);
        Assert.NotNull(_classes.Start(1));
    }

    [Theory]
    [InlineData(" abc-2 34 ", "ABC234")]
    [InlineData("¿ñ?", "")]
    [InlineData(null, "")]
    public void Code_IsReadAsPeopleTypeIt(string? typed, string expected) =>
        Assert.Equal(expected, ClassCode.Normalize(typed));

    [Fact]
    public void View_RejectsWhatIsOutsideTheImage()
    {
        Assert.True(View(1).IsValid);
        Assert.False(View(1.01).IsValid);
        Assert.False(View(double.NaN).IsValid);
        Assert.False((View(0.5) with { Zoom = 0 }).IsValid);
        Assert.False((View(0.5) with { Structure = new string('a', 81) }).IsValid);
    }
}
