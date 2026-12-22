using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Usage;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services.Implementations;

internal class UsageService(IUsageRepository repository) : IUsageService
{
    public Task<UsageReportDto> GetReportAsync(int days) => repository.GetReportAsync(days);
}
