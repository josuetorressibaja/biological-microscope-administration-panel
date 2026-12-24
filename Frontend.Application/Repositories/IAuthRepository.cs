using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

public interface IAuthRepository
{
    /// <summary>Returns a session for valid credentials, or null if the API rejects them.</summary>
    Task<UserSession?> LoginAsync(LoginDto dto);

    /// <summary>Returns a read-only demo session, or null if the API has no demo account.</summary>
    Task<UserSession?> DemoLoginAsync();

    Task<bool> IsDemoLoginEnabledAsync();
}
