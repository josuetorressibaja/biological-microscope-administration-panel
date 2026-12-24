using System.Text.Json;
using Microsoft.JSInterop;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.Auth;

/// <summary>
/// Stores the session in the browser's localStorage so it survives reloads. Registered as a
/// singleton: the HTTP handler and the UI must see the same instance to share change events.
/// </summary>
internal sealed class LocalStorageSessionStore(IJSRuntime js) : ISessionStore
{
    private const string Key = "biomicroscope.session";
    private UserSession? _cached;
    private bool _loaded;

    public event Action? SessionChanged;

    public async Task<UserSession?> GetAsync()
    {
        if (!_loaded)
        {
            _cached = await ReadAsync();
            _loaded = true;
        }

        if (_cached is not null && _cached.IsExpired(DateTime.UtcNow))
        {
            await ClearAsync();
        }
        return _cached;
    }

    public async Task SetAsync(UserSession session)
    {
        _cached = session;
        _loaded = true;
        await js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(session));
        SessionChanged?.Invoke();
    }

    public async Task ClearAsync()
    {
        var hadSession = _cached is not null;
        _cached = null;
        _loaded = true;
        await js.InvokeVoidAsync("localStorage.removeItem", Key);
        if (hadSession) SessionChanged?.Invoke();
    }

    private async Task<UserSession?> ReadAsync()
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<UserSession>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
