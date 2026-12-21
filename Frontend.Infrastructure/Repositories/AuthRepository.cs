using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;
using UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.ApiClient;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.Repositories;

internal sealed class AuthRepository(BioMicroscopeApiClient client) : IAuthRepository
{
    public async Task<UserSession?> LoginAsync(LoginDto dto) =>
        ToSession(await client.LoginAsync(new LoginRequest(dto.Email, dto.Password)));

    public async Task<UserSession?> DemoLoginAsync() => ToSession(await client.DemoLoginAsync());

    public async Task<bool> IsDemoLoginEnabledAsync() =>
        (await client.GetAuthOptionsAsync())?.DemoLoginEnabled ?? false;

    private static UserSession? ToSession(LoginResponse? r) =>
        r is null ? null : new UserSession(r.AccessToken, r.ExpiresAtUtc, r.Email, r.Roles);
}
