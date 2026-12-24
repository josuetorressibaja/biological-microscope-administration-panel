using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

internal sealed class EfImageRepository(AppDbContext context) : IImageRepository
{
    public async Task<Image> CreateAsync(Image image)
    {
        context.Images.Add(image);
        await context.SaveChangesAsync();
        return image;
    }

    public Task<Image?> ReadAsync(int id) =>
        context.Images.AsNoTracking().Include(i => i.Slide).FirstOrDefaultAsync(i => i.Id == id);

    public Task<List<Image>> ListBySlideAsync(int slideId) =>
        context.Images.AsNoTracking()
            .Where(i => i.SlideId == slideId)
            .OrderBy(i => i.Order)
            .ToListAsync();

    public async Task<Image> UpdateAsync(Image image)
    {
        // Load a tracked instance and apply only the mutable fields.
        var tracked = await context.Images.FindAsync(image.Id)
            ?? throw new NotFoundException($"Image {image.Id} not found.");
        tracked.Order = image.Order;
        tracked.Objective = image.Objective;
        tracked.MicronsPerPixel = image.MicronsPerPixel;
        await context.SaveChangesAsync();
        return tracked;
    }

    public async Task<Image?> TakeNextToProcessAsync()
    {
        var id = await context.Images
            .Where(i => i.Status == ImageStatus.Processing)
            .OrderBy(i => i.Id)
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync();
        if (id is null) return null;

        await context.Images.Where(i => i.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.ProcessingAttempts, i => i.ProcessingAttempts + 1));
        return await ReadAsync(id.Value);
    }

    public async Task<bool> SetReadyAsync(int id, int width, int height) =>
        await context.Images.Where(i => i.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(i => i.Status, ImageStatus.Ready)
            .SetProperty(i => i.ProcessingError, (ImageProcessingError?)null)
            .SetProperty(i => i.Width, width)
            .SetProperty(i => i.Height, height)) > 0;

    public async Task<bool> SetFailedAsync(int id, ImageProcessingError error) =>
        await context.Images.Where(i => i.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(i => i.Status, ImageStatus.Failed)
            .SetProperty(i => i.ProcessingError, error)) > 0;

    public async Task<bool> SetFirstViewedAsync(int id, DateTime viewedAt) =>
        await context.Images.Where(i => i.Id == id && i.FirstViewedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.FirstViewedAt, viewedAt)) > 0;

    public async Task<bool> RequeueAsync(int id) =>
        await context.Images.Where(i => i.Id == id && i.Status == ImageStatus.Failed).ExecuteUpdateAsync(s => s
            .SetProperty(i => i.Status, ImageStatus.Processing)
            .SetProperty(i => i.ProcessingError, (ImageProcessingError?)null)
            .SetProperty(i => i.ProcessingAttempts, 0)) > 0;

    public async Task DeleteAsync(int id)
    {
        var target = context.Images.Where(i => i.Id == id);
        var deleted = await context.DeleteWithFilesAsync(target, target);
        if (deleted == 0) throw new NotFoundException($"Image {id} not found.");
    }
}
