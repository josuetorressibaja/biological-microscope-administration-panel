using Microsoft.EntityFrameworkCore;
using Moq;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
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

    private static Mock<IFileStorageService> EmptyStorage()
    {
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>()))
            .ReturnsAsync((Stream _, string name) => $"/uploads/{Guid.NewGuid()}_{name}");
        return storage;
    }

    [Fact]
    public async Task SeedAsync_WithStorage_AddsCalibratedImagesToTheQueue()
    {
        // Arrange
        using var database = new SqliteTestDatabase();

        // Act
        await DemoDataSeeder.SeedAsync(database.Context, EmptyStorage().Object);

        // Assert
        using var check = database.CreateContext();
        var slides = await check.Slides.Include(s => s.Images).ThenInclude(i => i.Annotations).Where(s => s.Images.Any()).ToListAsync();
        Assert.Equal(6, slides.Count);
        Assert.All(slides, s => Assert.Contains("sintéticas", s.Observations!.Value));
        Assert.All(slides.SelectMany(s => s.Images), i =>
        {
            Assert.Equal(ImageStatus.Processing, i.Status);
            Assert.NotNull(i.Objective);
            Assert.NotNull(i.MicronsPerPixel);
        });
        Assert.Equal(5, slides.SelectMany(s => s.Images).Count(i => i.Annotations.Count > 0));
    }

    [Fact]
    public async Task RestoreLostImagesAsync_SavesAgainOnlySampleImagesWithoutAFile()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        await DemoDataSeeder.SeedAsync(database.Context, EmptyStorage().Object);
        using var context = database.CreateContext();
        var images = await context.Images.OrderBy(i => i.Id).ToListAsync();
        context.Images.Add(new Image(ImageUrl.Create("/uploads/own"), ImageFileName.Create("own.jpg"), ImageOrder.Create(6), images[0].SlideId));
        await context.SaveChangesAsync();
        var storage = EmptyStorage();
        storage.Setup(s => s.OpenAsync(images[0].FileUrl.Value, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream([1]));

        // Act
        var restored = await DemoDataSeeder.RestoreLostImagesAsync(context, storage.Object);

        // Assert
        using var check = database.CreateContext();
        Assert.Equal(images.Count - 1, restored);
        Assert.Equal(images[0].FileUrl, (await check.Images.SingleAsync(i => i.Id == images[0].Id)).FileUrl);
        Assert.NotEqual(images[1].FileUrl, (await check.Images.SingleAsync(i => i.Id == images[1].Id)).FileUrl);
        storage.Verify(s => s.SaveAsync(It.IsAny<Stream>(), "own.jpg"), Times.Never);
    }
}
