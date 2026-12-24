using System.Net;
using System.Net.Http.Headers;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.Auth;

/// <summary>
/// Adds the bearer token to API requests. If the API answers 401 to an authenticated request
/// (expired or revoked token), the session is cleared so the UI sends the user to the login page.
/// </summary>
internal sealed class AuthTokenHandler(ISessionStore sessions) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var isAuthEndpoint = request.RequestUri?.AbsolutePath.Contains("/api/auth/") ?? false;
        var session = isAuthEndpoint ? null : await sessions.GetAsync();
        if (session is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        var response = await base.SendAsync(request, cancellationToken);

        if (session is not null && response.StatusCode == HttpStatusCode.Unauthorized)
            await sessions.ClearAsync();

        return response;
    }
}
