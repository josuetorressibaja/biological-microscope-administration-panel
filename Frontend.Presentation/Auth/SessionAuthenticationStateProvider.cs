using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Presentation.Auth;

/// <summary>
/// Exposes the stored session to Blazor's authorization components. The API is the real
/// gatekeeper; this only decides what the UI shows and when to send the user to /login.
/// </summary>
internal sealed class SessionAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private readonly ISessionStore _sessions;

    public SessionAuthenticationStateProvider(ISessionStore sessions)
    {
        _sessions = sessions;
        _sessions.SessionChanged += OnSessionChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var session = await _sessions.GetAsync();
        if (session is null) return Anonymous;

        var claims = new List<Claim> { new(ClaimTypes.Name, session.Email), new(ClaimTypes.Email, session.Email) };
        claims.AddRange(session.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "jwt")));
    }

    private void OnSessionChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose() => _sessions.SessionChanged -= OnSessionChanged;
}
