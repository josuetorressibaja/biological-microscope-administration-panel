using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Diagnostics;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Imaging;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Services.Imaging;

public class ImageWorkerTests
{
    private readonly Mock<IImageRepository> _images = new();
    private readonly Mock<IPendingFileDeletionRepository> _deletions = new();
    private readonly Mock<IFileStorageService> _storage = new();
    private readonly Mock<IPublicCollectionCache> _cache = new();

    public ImageWorkerTests() => _deletions.Setup(d => d.ListAsync()).ReturnsAsync([]);

    private static Image NewImage(int attempts) => new(7, ImageUrl.Create("/uploads/a.png"),
        ImageFileName.Create("a.png"), ImageOrder.Create(1), DateTime.UtcNow, 1) { ProcessingAttempts = attempts };

    /// <summary>Runs the worker until its queue is empty.</summary>
    private async Task RunAsync(params Image[] queue)
    {
        var drained = new TaskCompletionSource();
        var pending = new Queue<Image>(queue);
        _images.Setup(i => i.TakeNextToProcessAsync()).ReturnsAsync(() =>
        {
            if (pending.TryDequeue(out var next)) return next;
            drained.TrySetResult();
            return null;
        });
        await using var services = new ServiceCollection()
            .AddSingleton(_images.Object).AddSingleton(_deletions.Object).BuildServiceProvider();
        using var worker = new ImageWorker(services.GetRequiredService<IServiceScopeFactory>(), new ImageWorkerSignal(),
            new ImageProcessor(_storage.Object), _storage.Object, _cache.Object, NullLogger<ImageWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await drained.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await worker.StopAsync(CancellationToken.None);
    }

    private void StoreOriginal() =>
        _storage.Setup(s => s.OpenAsync("/uploads/a.png", null, It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            using var image = NetVips.Image.Black(30, 20, bands: 3);
            return new MemoryStream(image.PngsaveBuffer());
        });

    [Fact]
    public async Task ProcessedImage_IsMarkedReady_AndThePublicCacheIsCleared()
    {
        StoreOriginal();
        _images.Setup(i => i.SetReadyAsync(7, 30, 20)).ReturnsAsync(true);

        await RunAsync(NewImage(attempts: 1));

        _images.Verify(i => i.SetReadyAsync(7, 30, 20), Times.Once);
        _storage.Verify(s => s.SaveDerivedAsync("/uploads/a.png", "tiles_files/0/0_0.jpg", It.IsAny<Stream>(), It.IsAny<CancellationToken>()));
        _cache.Verify(c => c.InvalidateAsync(), Times.Once);
    }

    [Fact]
    public async Task ImageDeletedWhileProcessing_HasItsFilesRemovedAgain()
    {
        StoreOriginal();
        _images.Setup(i => i.SetReadyAsync(7, 30, 20)).ReturnsAsync(false);

        await RunAsync(NewImage(attempts: 1));

        _storage.Verify(s => s.DeleteAsync("/uploads/a.png"), Times.Once);
    }

    [Fact]
    public async Task MissingOriginal_FailsWithoutRetrying()
    {
        await RunAsync(NewImage(attempts: 1));

        _images.Verify(i => i.SetFailedAsync(7, ImageProcessingError.FileMissing), Times.Once);
    }

    [Fact]
    public async Task ImageOutOfAttempts_FailsWithoutBeingProcessed()
    {
        await RunAsync(NewImage(attempts: ImageWorker.MaxAttempts + 1));

        _images.Verify(i => i.SetFailedAsync(7, ImageProcessingError.Unexpected), Times.Once);
        _storage.Verify(s => s.OpenAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FailedFileDeletion_StaysPending_AndDoesNotBlockTheRest()
    {
        _deletions.Setup(d => d.ListAsync()).ReturnsAsync(
            [new PendingFileDeletion(ImageUrl.Create("/uploads/bad")), new PendingFileDeletion(ImageUrl.Create("/uploads/good"))]);
        _storage.Setup(s => s.DeleteAsync("/uploads/bad")).ThrowsAsync(new IOException("storage down"));

        await RunAsync();

        _storage.Verify(s => s.DeleteAsync("/uploads/good"), Times.Once);
        _deletions.Verify(d => d.CompleteAsync(It.IsAny<int>()), Times.Once);
    }

    [Theory]
    [InlineData(true, ActivityStatusCode.Unset)]
    [InlineData(false, ActivityStatusCode.Error)]
    public async Task Processing_JoinsTheTraceOfTheUpload(bool fileExists, ActivityStatusCode expected)
    {
        if (fileExists) StoreOriginal();
        _images.Setup(i => i.SetReadyAsync(7, 30, 20)).ReturnsAsync(true);
        var upload = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
        var finished = new System.Collections.Concurrent.ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == Telemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = finished.Enqueue,
        };
        ActivitySource.AddActivityListener(listener);
        var image = NewImage(attempts: 1);
        image.TraceParent = $"00-{upload.TraceId}-{upload.SpanId}-01";

        await RunAsync(image);

        var step = Assert.Single(finished, a => a.TraceId == upload.TraceId);
        Assert.Equal((upload.SpanId, "process image", expected), (step.ParentSpanId, step.OperationName, step.Status));
    }
}
