using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Persistence;

public class DemoDataSeederTests
{
    [Fact]
    public async Task SeedAsync_EmptyDatabase_InsertsGroupsBoxesAndSlides()
    {
        // Arrange
        using var database = new SqliteTestDatabase();

        // Act
        var seeded = await DemoDataSeeder.SeedAsync(database.Context);

        // Assert
        using var check = database.CreateContext();
        Assert.True(seeded);
        Assert.True(await check.Groups.AnyAsync());
        Assert.True(await check.Boxes.AnyAsync());
        Assert.True(await check.Slides.AnyAsync());
    }

    [Fact]
    public async Task SeedAsync_EverySlide_BelongsToAnExistingBox()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        await DemoDataSeeder.SeedAsync(database.Context);

        // Act
        using var check = database.CreateContext();
        var boxIds = await check.Boxes.Select(b => b.Id).ToListAsync();
        var slideBoxIds = await check.Slides.Select(s => s.BoxId).ToListAsync();

        // Assert
        Assert.All(slideBoxIds, id => Assert.Contains(id, boxIds));
    }

    [Fact]
    public async Task SeedAsync_DatabaseAlreadyHasGroups_DoesNothing()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        database.Context.Groups.Add(new Group(GroupName.Create("Existente")));
        await database.Context.SaveChangesAsync();

        // Act
        var seeded = await DemoDataSeeder.SeedAsync(database.Context);

        // Assert
        using var check = database.CreateContext();
        Assert.False(seeded);
        Assert.Equal(1, await check.Groups.CountAsync());
        Assert.False(await check.Slides.AnyAsync());
    }

    [Fact]
    public async Task SeedAsync_CalledTwice_DoesNotDuplicateData()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        await DemoDataSeeder.SeedAsync(database.Context);
        using var first = database.CreateContext();
        var slidesAfterFirst = await first.Slides.CountAsync();

        // Act
        var seededAgain = await DemoDataSeeder.SeedAsync(database.CreateContext());

        // Assert
        using var check = database.CreateContext();
        Assert.False(seededAgain);
        Assert.Equal(slidesAfterFirst, await check.Slides.CountAsync());
    }
}
