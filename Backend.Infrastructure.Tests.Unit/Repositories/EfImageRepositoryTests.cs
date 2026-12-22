using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Repositories;

public class EfImageRepositoryTests
{
    private static Image NewImage(int slideId, int order) => new(
        ImageUrl.Create($"/img{order}.jpg"), ImageFileName.Create($"img{order}.jpg"),
        ImageOrder.Create(order), slideId);

    private static async Task<int> SeedSlideAsync(AppDbContext context)
    {
        var group = new Group(GroupName.Create("Bacteria"));
        context.Groups.Add(group);
        await context.SaveChangesAsync();

        var box = new Box(BoxNumber.Create(7), BoxName.Create("Cyanobacteria"), group.Id);
        context.Boxes.Add(box);
        await context.SaveChangesAsync();

        var slide = new Slide(SlideCode.Create("1TB07"), SlideName.Create("Gloecapsa"), box.Id);
        context.Slides.Add(slide);
        await context.SaveChangesAsync();
        return slide.Id;
    }

    [Fact]
    public async Task CreateAsync_ValidImage_AssignsGeneratedId()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var slideId = await SeedSlideAsync(database.Context);
        var repository = new EfImageRepository(database.Context);

        // Act
        var created = await repository.CreateAsync(NewImage(slideId, 1));

        // Assert
        Assert.True(created.Id > 0);
    }

    [Fact]
    public async Task ReadAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var repository = new EfImageRepository(database.Context);

        // Act
        var result = await repository.ReadAsync(1);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task ListBySlideAsync_ReturnsOnlyImagesForRequestedSlide()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var targetSlideId = await SeedSlideAsync(database.Context);
        var otherSlideId = await SeedSlideAsync(database.Context);
        var repository = new EfImageRepository(database.Context);
        await repository.CreateAsync(NewImage(targetSlideId, 1));
        await repository.CreateAsync(NewImage(otherSlideId, 1));

        // Act
        var result = await repository.ListBySlideAsync(targetSlideId);

        // Assert
        Assert.Single(result);
    }

    [Fact]
    public async Task ListBySlideAsync_ReturnsImagesOrderedByOrder()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var slideId = await SeedSlideAsync(database.Context);
        var repository = new EfImageRepository(database.Context);
        await repository.CreateAsync(NewImage(slideId, 3));
        await repository.CreateAsync(NewImage(slideId, 1));
        await repository.CreateAsync(NewImage(slideId, 2));

        // Act
        var result = await repository.ListBySlideAsync(slideId);

        // Assert
        Assert.Equal([1, 2, 3], result.Select(i => i.Order.Value));
    }

    [Fact]
    public async Task UpdateAsync_ExistingImage_PersistsNewOrder()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var slideId = await SeedSlideAsync(database.Context);
        var created = await new EfImageRepository(database.Context).CreateAsync(NewImage(slideId, 1));
        var updated = new Image(created.Id, created.FileUrl, created.FileName,
            ImageOrder.Create(6), created.UploadedAt, slideId);

        // Act
        using var updateContext = database.CreateContext();
        await new EfImageRepository(updateContext).UpdateAsync(updated);

        // Assert
        var result = await new EfImageRepository(database.Context).ReadAsync(created.Id);
        Assert.Equal(6, result!.Order.Value);
    }

    [Fact]
    public async Task UpdateAsync_NonExistingId_ThrowsNotFoundException()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var slideId = await SeedSlideAsync(database.Context);
        var repository = new EfImageRepository(database.Context);
        var image = new Image(1, ImageUrl.Create("/img.jpg"), ImageFileName.Create("img.jpg"),
            ImageOrder.Create(1), DateTime.UtcNow, slideId);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.UpdateAsync(image));
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_RemovesImage()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var slideId = await SeedSlideAsync(database.Context);
        var repository = new EfImageRepository(database.Context);
        var created = await repository.CreateAsync(NewImage(slideId, 1));

        // Act
        await repository.DeleteAsync(created.Id);
        var result = await repository.ReadAsync(created.Id);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_NonExistingId_ThrowsNotFoundException()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var repository = new EfImageRepository(database.Context);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.DeleteAsync(1));
    }

    [Fact]
    public async Task TakeNextToProcessAsync_ReturnsOldestPendingImage_CountingAttempts()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var slideId = await SeedSlideAsync(database.Context);
        var repository = new EfImageRepository(database.Context);
        var first = await repository.CreateAsync(NewImage(slideId, 2));
        await repository.CreateAsync(NewImage(slideId, 1));

        // Act
        await repository.TakeNextToProcessAsync();
        var taken = await repository.TakeNextToProcessAsync();

        // Assert
        Assert.Equal(first.Id, taken!.Id);
        Assert.Equal(2, taken.ProcessingAttempts);
    }

    [Fact]
    public async Task SetReadyAsync_StoresSize_AndRemovesImageFromTheQueue()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var repository = new EfImageRepository(database.Context);
        var image = await repository.CreateAsync(NewImage(await SeedSlideAsync(database.Context), 1));

        // Act
        var updated = await repository.SetReadyAsync(image.Id, 800, 600);
        var stored = await repository.ReadAsync(image.Id);

        // Assert
        Assert.True(updated);
        Assert.Equal((ImageStatus.Ready, 800, 600), (stored!.Status, stored.Width, stored.Height));
        Assert.Null(await repository.TakeNextToProcessAsync());
    }

    [Fact]
    public async Task SetReadyAsync_DeletedImage_ReturnsFalse()
    {
        using var database = new SqliteTestDatabase();
        Assert.False(await new EfImageRepository(database.Context).SetReadyAsync(1, 800, 600));
    }

    [Fact]
    public async Task RequeueAsync_OnlyRestartsFailedImages()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var repository = new EfImageRepository(database.Context);
        var image = await repository.CreateAsync(NewImage(await SeedSlideAsync(database.Context), 1));
        await repository.TakeNextToProcessAsync();

        // Act
        var whileProcessing = await repository.RequeueAsync(image.Id);
        await repository.SetFailedAsync(image.Id, ImageProcessingError.InvalidImage);
        var afterFailing = await repository.RequeueAsync(image.Id);
        var stored = await repository.ReadAsync(image.Id);

        // Assert
        Assert.False(whileProcessing);
        Assert.True(afterFailing);
        Assert.Equal((ImageStatus.Processing, null, 0), (stored!.Status, stored.ProcessingError, stored.ProcessingAttempts));
    }

    [Theory]
    [InlineData("image")]
    [InlineData("slide")]
    [InlineData("box")]
    [InlineData("group")]
    public async Task Deleting_AtAnyLevel_RecordsTheFilesToRemove(string level)
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var context = database.Context;
        var image = await new EfImageRepository(context).CreateAsync(NewImage(await SeedSlideAsync(context), 1));
        var box = context.Boxes.Single();

        // Act
        await (level switch
        {
            "image" => new EfImageRepository(context).DeleteAsync(image.Id),
            "slide" => new EfSlideRepository(context).DeleteAsync(image.SlideId),
            "box" => new EfBoxRepository(context).DeleteAsync(box.Id),
            _ => new EfGroupRepository(context).DeleteAsync(box.GroupId),
        });

        // Assert
        var deletions = new EfPendingFileDeletionRepository(context);
        var pending = Assert.Single(await deletions.ListAsync());
        Assert.Equal(image.FileUrl, pending.FileUrl);
        Assert.Null(await new EfImageRepository(context).ReadAsync(image.Id));
        await deletions.CompleteAsync(pending.Id);
        Assert.Empty(await deletions.ListAsync());
    }
}
