using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

/// <summary>Keeps the current session across page reloads and announces when it changes.</summary>
public interface ISessionStore
{
    /// <summary>Raised after the session is saved or cleared (including when the API rejects the token).</summary>
    event Action? SessionChanged;

    /// <summary>The stored session, or null if there is none or it has expired.</summary>
    Task<UserSession?> GetAsync();
    Task SetAsync(UserSession session);
    Task ClearAsync();
}
