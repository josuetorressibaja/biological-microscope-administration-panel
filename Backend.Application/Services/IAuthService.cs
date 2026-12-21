namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Successful login: a signed access token plus who it was issued to.</summary>
public sealed record AuthResult(string AccessToken, DateTime ExpiresAtUtc, string Email, IReadOnlyList<string> Roles);

/// <summary>Validates user credentials and issues access tokens.</summary>
public interface IAuthService
{
    /// <summary>Returns a token for valid credentials, or null if they are wrong or the account is locked out.</summary>
    Task<AuthResult?> LoginAsync(string email, string password);

    /// <summary>True when a read-only demo account is configured for one-click access.</summary>
    bool IsDemoLoginEnabled { get; }

    /// <summary>Issues a token for the configured demo viewer account, or null if there is none.</summary>
    Task<AuthResult?> LoginAsDemoViewerAsync();
}
