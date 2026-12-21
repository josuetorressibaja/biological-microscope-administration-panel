namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

public interface IAuthService
{
    /// <summary>Signs in and stores the session. Returns false for wrong credentials.</summary>
    Task<bool> LoginAsync(string email, string password);

    /// <summary>Signs in as the read-only demo account. Returns false if there is none.</summary>
    Task<bool> DemoLoginAsync();

    Task<bool> IsDemoLoginEnabledAsync();

    Task LogoutAsync();
}
