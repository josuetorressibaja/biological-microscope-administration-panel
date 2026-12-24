using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Repositories;

public class EfUsageRepositoryTests
{
    [Fact]
    public async Task Increments_AddUpPerDaySlideAndEvent()
    {
        using var database = new SqliteTestDatabase();
        var group = new Group(GroupName.Create("Bacteria"));
        database.Context.Groups.Add(group);
        await database.Context.SaveChangesAsync();
        var box = new Box(BoxNumber.Create(7), BoxName.Create("Cyanobacteria"), group.Id);
        database.Context.Boxes.Add(box);
        await database.Context.SaveChangesAsync();
        var slide = new Slide(SlideCode.Create("1TB07"), SlideName.Create("Gloeocapsa"), box.Id);
        database.Context.Slides.Add(slide);
        await database.Context.SaveChangesAsync();
        var repository = new EfUsageRepository(database.Context);
        var today = new DateOnly(2026, 12, 21);

        await repository.IncrementAsync(today, slide.Id, UsageEvent.Opening);
        await repository.IncrementAsync(today, slide.Id, UsageEvent.Opening);
        await repository.IncrementAsync(today, slide.Id, UsageEvent.Objective40);
        await repository.IncrementAsync(today.AddDays(-1), slide.Id, UsageEvent.Opening);

        var counts = await repository.ListSinceAsync(today);
        Assert.Equal([(UsageEvent.Opening, 2), (UsageEvent.Objective40, 1)],
            counts.OrderBy(c => c.Event).Select(c => (c.Event, c.Count)));
    }
}
