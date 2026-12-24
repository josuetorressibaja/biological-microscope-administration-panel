namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Short-lived token that lets a signed-in user load images that are not public.</summary>
public sealed record MediaToken(string Token, DateTime ExpiresAtUtc);

/// <summary>
/// Issues and checks media tokens. An &lt;img&gt; tag can't send an Authorization header, so the token
/// travels in the URL; it only grants reading images, never access to the API.
/// </summary>
public interface IMediaTokenService
{
    MediaToken Create();

    bool IsValid(string? token);
}
