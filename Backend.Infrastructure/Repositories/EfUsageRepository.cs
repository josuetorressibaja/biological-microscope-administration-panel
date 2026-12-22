using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;

internal sealed class EfUsageRepository(AppDbContext context) : IUsageRepository
{
    // A whole class may open the same image at once, so reading, adding and writing would lose counts.
    public Task IncrementAsync(DateOnly date, int slideId, UsageEvent usageEvent)
    {
        var name = usageEvent.ToString();
        return context.Database.ExecuteSqlAsync($"""
            INSERT INTO uso_lamina (fecha, lamina_id, evento, cantidad) VALUES ({date}, {slideId}, {name}, 1)
            ON CONFLICT (fecha, lamina_id, evento) DO UPDATE SET cantidad = uso_lamina.cantidad + 1
            """);
    }

    public Task<List<SlideUsage>> ListSinceAsync(DateOnly date) =>
        context.SlideUsages.AsNoTracking().Where(u => u.Date >= date).ToListAsync();

    public Task<List<Slide>> ListSlidesAsync() => context.Slides.AsNoTracking().ToListAsync();
}
