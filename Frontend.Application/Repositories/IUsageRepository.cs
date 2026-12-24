using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Usage;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

public interface IUsageRepository
{
    Task<UsageReportDto> GetReportAsync(int days);
}
