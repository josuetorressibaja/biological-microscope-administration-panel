namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;

public record LoginDto(string Email, string Password);

/// <summary>The signed-in user's session: the bearer token plus who it belongs to.</summary>
public record UserSession(string AccessToken, DateTime ExpiresAtUtc, string Email, IReadOnlyList<string> Roles)
{
    public const string AdminRole = "Admin";

    public bool IsExpired(DateTime nowUtc) => nowUtc >= ExpiresAtUtc;
    public bool IsAdmin => Roles.Contains(AdminRole);
}
