using System.Reflection;
using Moq;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services.Implementations;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Tests.Unit.Services;

public class UsageServiceTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    // Still the 21st in Costa Rica.
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 5, 59, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly Mock<IUsageRepository> _usage = new();
    private readonly Mock<IImageRepository> _images = new();
    private readonly UsageService _service;

    public UsageServiceTests() => _service = new UsageService(_usage.Object, _images.Object, new FixedTime(Now));

    private static Slide NewSlide(int id, string name, bool isPublished = true) =>
        new(id, SlideCode.Create($"1TB{id:00}"), SlideName.Create(name), 1) { IsPublished = isPublished };

    private void StoreImage(bool isPublished = true, ImageStatus status = ImageStatus.Ready, int? objective = 40)
    {
        var image = new Image(7, ImageUrl.Create("/uploads/a.png"), ImageFileName.Create("a.png"), ImageOrder.Create(1), Now.UtcDateTime, 3)
        {
            Status = status,
            Objective = objective is { } value ? Objective.Create(value) : null,
        };
        // Only EF Core sets it.
        typeof(Image).GetProperty(nameof(Image.Slide), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(image, NewSlide(3, "Nostoc", isPublished));
        _images.Setup(i => i.ReadAsync(7)).ReturnsAsync(image);
    }

    [Fact]
    public async Task FirstImage_CountsTheOpeningAndTheObjective_OnTheLocalDay()
    {
        StoreImage();

        Assert.True(await _service.RecordImageOpenedAsync(7, isFirst: true));

        _usage.Verify(u => u.IncrementAsync(Today, 3, UsageEvent.Opening), Times.Once);
        _usage.Verify(u => u.IncrementAsync(Today, 3, UsageEvent.Objective40), Times.Once);
        _usage.VerifyNoOtherCalls();
        _images.Verify(i => i.SetFirstViewedAsync(7, Now.UtcDateTime), Times.Once);
    }

    [Fact]
    public async Task AnotherImageOfTheSlide_CountsOnlyTheObjective()
    {
        StoreImage(objective: 4);

        await _service.RecordImageOpenedAsync(7, isFirst: false);

        _usage.Verify(u => u.IncrementAsync(Today, 3, UsageEvent.Objective4), Times.Once);
        _usage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, ImageStatus.Ready)]
    [InlineData(true, ImageStatus.Processing)]
    public async Task ImageThatIsNotPublic_CountsNothing(bool isPublished, ImageStatus status)
    {
        StoreImage(isPublished, status);

        Assert.False(await _service.RecordImageOpenedAsync(7, isFirst: true));
        Assert.False(await _service.RecordImageOpenedAsync(8, isFirst: true));

        _usage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Report_FillsEmptyDays_AndRanksSlides()
    {
        _usage.Setup(u => u.ListSinceAsync(Today.AddDays(-2))).ReturnsAsync(
        [
            new(Today, 1, UsageEvent.Opening, 2), new(Today, 2, UsageEvent.Opening, 5), new(Today, 2, UsageEvent.Objective10, 9),
            new(Today.AddDays(-2), 1, UsageEvent.Opening, 1), new(Today, 1, UsageEvent.LiveClass, 1),
        ]);
        _usage.Setup(u => u.ListSlidesAsync()).ReturnsAsync(
        [
            NewSlide(1, "Nostoc"), NewSlide(2, "Volvox", isPublished: false), NewSlide(3, "Spirogyra"), NewSlide(4, "Draft", isPublished: false),
        ]);

        var report = await _service.GetReportAsync(3);

        Assert.Equal([1, 0, 7], report.Daily.Select(d => d.Openings));
        Assert.Equal([(4, 0), (10, 9), (40, 0), (100, 0)], report.Objectives.Select(o => (o.Objective, o.ImagesOpened)));
        Assert.Equal([("Volvox", 5, 0), ("Nostoc", 3, 1), ("Spirogyra", 0, 0)], report.Slides.Select(s => (s.Name, s.Openings, s.LiveClasses)));
    }
}
