using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Diagnostics;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Imaging;

/// <summary>
/// Processes uploaded images and removes the files of deleted ones, in the background. The queue is
/// the database itself, so work interrupted by a restart resumes when the application starts again.
/// </summary>
internal sealed class ImageWorker(
    IServiceScopeFactory scopes,
    ImageWorkerSignal signal,
    ImageProcessor processor,
    IFileStorageService storage,
    IPublicCollectionCache publicCache,
    ILogger<ImageWorker> logger) : BackgroundService
{
    /// <summary>Also bounds how often an image that crashes the whole process is picked up again.</summary>
    public const int MaxAttempts = 3;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan OutageDelay = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeletePendingFilesAsync();
                await ProcessPendingImagesAsync(stoppingToken);
                // No polling: an idle database (e.g. Neon's free tier) can go to sleep.
                await signal.WaitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Image worker failed; trying again in {Delay}", OutageDelay);
                await Task.Delay(OutageDelay, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task DeletePendingFilesAsync()
    {
        using var scope = scopes.CreateScope();
        var deletions = scope.ServiceProvider.GetRequiredService<IPendingFileDeletionRepository>();
        foreach (var deletion in await deletions.ListAsync())
        {
            try
            {
                await storage.DeleteAsync(deletion.FileUrl.Value);
                await deletions.CompleteAsync(deletion.Id);
            }
            catch (Exception ex)
            {
                // Stays recorded, so it is tried again on the next wake-up.
                logger.LogWarning(ex, "Could not delete {FileUrl} from storage", deletion.FileUrl.Value);
            }
        }
    }

    private async Task ProcessPendingImagesAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            using var scope = scopes.CreateScope();
            var images = scope.ServiceProvider.GetRequiredService<IImageRepository>();
            var image = await images.TakeNextToProcessAsync();
            if (image is null) return;
            await ProcessAsync(image, images, cancellationToken);
        }
    }

    private async Task ProcessAsync(Image image, IImageRepository images, CancellationToken cancellationToken)
    {
        if (image.ProcessingAttempts > MaxAttempts)
        {
            await images.SetFailedAsync(image.Id, ImageProcessingError.Unexpected);
            return;
        }

        using var activity = Telemetry.StartImageStep("process image", image.TraceParent, image.Id);
        activity?.SetTag("image.attempt", image.ProcessingAttempts);
        var startedAt = Stopwatch.GetTimestamp();
        void Finish(string outcome, Exception? error = null)
        {
            Telemetry.ProcessingDuration.Record(Stopwatch.GetElapsedTime(startedAt).TotalSeconds,
                new KeyValuePair<string, object?>("outcome", outcome));
            if (error is null) return;
            activity?.AddException(error);
            activity?.SetStatus(ActivityStatusCode.Error, error.Message);
        }

        int width, height;
        try
        {
            (width, height) = await processor.ProcessAsync(image.FileUrl.Value, cancellationToken);
            Finish("ready");
        }
        catch (ImageRejectedException ex)
        {
            Finish("rejected", ex);
            logger.LogWarning(ex, "Image {ImageId} can't be processed: {Error}", image.Id, ex.Error);
            await images.SetFailedAsync(image.Id, ex.Error);
            return;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            Finish("failed", ex);
            logger.LogError(ex, "Processing image {ImageId} failed (attempt {Attempt}/{MaxAttempts})",
                image.Id, image.ProcessingAttempts, MaxAttempts);
            await Task.Delay(RetryDelay, cancellationToken);
            return;
        }

        if (await images.SetReadyAsync(image.Id, width, height))
        {
            await publicCache.InvalidateAsync();
            logger.LogInformation("Image {ImageId} is ready ({Width}x{Height})", image.Id, width, height);
        }
        else
        {
            // Deleted while it was being processed: its files may have been written after the cleanup.
            await storage.DeleteAsync(image.FileUrl.Value);
        }
    }
}
