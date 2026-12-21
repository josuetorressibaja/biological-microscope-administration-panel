namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;

/// <summary>Request body for POST /api/auth/login.</summary>
public record LoginRequest(string Email, string Password);

/// <summary>Successful login response with the bearer token to send on later requests.</summary>
public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string Email, IReadOnlyList<string> Roles);

/// <summary>Public login options, so the login page knows whether to offer demo access.</summary>
public record AuthOptionsResponse(bool DemoLoginEnabled);

/// <summary>The signed-in user, as seen by the API.</summary>
public record CurrentUserResponse(string Email, IReadOnlyList<string> Roles);
