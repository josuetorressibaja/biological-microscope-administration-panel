using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services.Implementations;

internal class AuthService(IAuthRepository repository, ISessionStore sessions) : IAuthService
{
    public async Task<bool> LoginAsync(string email, string password) =>
        await StoreAsync(await repository.LoginAsync(new LoginDto(email.Trim(), password)));

    public async Task<bool> DemoLoginAsync() => await StoreAsync(await repository.DemoLoginAsync());

    public Task<bool> IsDemoLoginEnabledAsync() => repository.IsDemoLoginEnabledAsync();

    public Task LogoutAsync() => sessions.ClearAsync();

    private async Task<bool> StoreAsync(UserSession? session)
    {
        if (session is null) return false;
        await sessions.SetAsync(session);
        return true;
    }
}
