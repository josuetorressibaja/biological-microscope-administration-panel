using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

/// <summary>Checks credentials against ASP.NET Core Identity and issues a JWT on success.</summary>
internal sealed class IdentityAuthService(
    UserManager<IdentityUser> users, JwtTokenGenerator tokens, IConfiguration configuration) : IAuthService
{
    private string? DemoViewerEmail => configuration["Auth:DemoViewer:Email"];

    public bool IsDemoLoginEnabled => !string.IsNullOrWhiteSpace(DemoViewerEmail);

    public async Task<AuthResult?> LoginAsDemoViewerAsync()
    {
        if (!IsDemoLoginEnabled) return null;
        var user = await users.FindByEmailAsync(DemoViewerEmail!);
        if (user is null) return null;

        // One-click access must never hand out admin rights, even if misconfigured.
        if (await users.IsInRoleAsync(user, Roles.Admin)) return null;
        return await IssueAsync(user);
    }

    public async Task<AuthResult?> LoginAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null) return null;

        if (await users.IsLockedOutAsync(user)) return null;

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return null;
        }

        await users.ResetAccessFailedCountAsync(user);
        return await IssueAsync(user);
    }

    private async Task<AuthResult> IssueAsync(IdentityUser user)
    {
        var roles = (await users.GetRolesAsync(user)).ToList();
        var (token, expires) = tokens.Create(user.Id, user.Email!, roles);
        return new AuthResult(token, expires, user.Email!, roles);
    }
}
