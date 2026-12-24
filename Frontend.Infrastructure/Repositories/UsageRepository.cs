using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Usage;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;
using UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.ApiClient;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.Repositories;

internal sealed class UsageRepository(BioMicroscopeApiClient client) : IUsageRepository
{
    public async Task<UsageReportDto> GetReportAsync(int days)
    {
        var r = await client.GetUsageAsync(days) ?? new UsageResponse([], [], []);
        return new UsageReportDto(
            r.Daily.Select(d => new DailyOpeningsDto(d.Date, d.Openings)).ToList(),
            r.Objectives.Select(o => new ObjectiveUseDto(o.Objective, o.ImagesOpened)).ToList(),
            r.Slides.Select(s => new SlideUseDto(s.Id, s.Code, s.Name, s.IsPublished, s.Openings, s.LiveClasses)).ToList());
    }
}
