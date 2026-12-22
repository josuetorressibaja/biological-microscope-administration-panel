using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Usage;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

public interface IUsageService
{
    /// <summary>Use of the virtual microscope in the last days, today included.</summary>
    Task<UsageReportDto> GetReportAsync(int days);
}
