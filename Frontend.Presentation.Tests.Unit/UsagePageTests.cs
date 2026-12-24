using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Usage;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Frontend.Presentation.Pages.Usage;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Presentation.Tests.Unit;

public class UsagePageTests : BunitContext, IAsyncLifetime
{
    private sealed class FakeUsage(UsageReportDto report) : IUsageService
    {
        public List<int> Requested { get; } = [];

        public Task<UsageReportDto> GetReportAsync(int days)
        {
            Requested.Add(days);
            return Task.FromResult(report);
        }
    }

    public UsagePageTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
    }

    public Task InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await base.DisposeAsync();

    private (IRenderedComponent<UsagePage> Page, FakeUsage Usage) RenderPage(params int[] openingsByDay)
    {
        var first = new DateOnly(2026, 12, 1);
        var usage = new FakeUsage(new UsageReportDto(
            openingsByDay.Select((openings, day) => new DailyOpeningsDto(first.AddDays(day), openings)).ToList(),
            [new(4, 0), new(10, 6), new(40, 3), new(100, 0)],
            [new(1, "1TB01", "Gloeocapsa", true, 1200, 2), new(2, "1TB02", "Nostoc", false, 7, 0), new(3, "1TB03", "Volvox", true, 0, 0)]));
        Services.AddSingleton<IUsageService>(usage);
        return (Render<UsagePage>(), usage);
    }

    [Fact]
    public void Summary_ShowsTotals_AndHowManyPublishedSlidesNobodyOpened()
    {
        var (page, _) = RenderPage(1200, 0, 7);

        var figures = page.FindAll(".usage-figure").Select(f => string.Join(' ', f.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries)));

        Assert.Equal(["1,207", "2", "1 de 2"], figures);
        Assert.Contains("ya no está publicada", page.Markup);
    }

    [Fact]
    public void DailyChart_ScalesToARoundMaximum()
    {
        var (page, _) = RenderPage(30, 0, 10);

        Assert.Equal(["height:75%", "height:0%", "height:25%"], page.FindAll(".usage-column").Select(c => c.GetAttribute("style")));
        Assert.Equal(["40", "20", "0"], page.FindAll(".usage-ticks span").Select(t => t.TextContent));
    }

    [Fact]
    public void PeriodWithoutUse_SaysSoInsteadOfAnEmptyChart()
    {
        var (page, _) = RenderPage(0, 0);

        Assert.Contains("Nadie ha abierto láminas en este período", page.Markup);
        Assert.Empty(page.FindAll(".usage-column"));
    }

    [Fact]
    public void ChoosingAPeriod_LoadsIt()
    {
        var (page, usage) = RenderPage(1);

        page.FindAll(".mud-toggle-item").Single(b => b.TextContent.Trim() == "90 días").Click();

        Assert.Equal([30, 90], usage.Requested);
    }
}
