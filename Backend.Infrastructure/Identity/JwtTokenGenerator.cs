using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

/// <summary>Creates signed JWT access tokens carrying the user's id, email and roles.</summary>
public sealed class JwtTokenGenerator(JwtSettings settings, TimeProvider clock)
{
    /// <summary>Short claim names, so the token payload is readable by the SPA as-is.</summary>
    public const string RoleClaim = "role";
    public const string EmailClaim = JwtRegisteredClaimNames.Email;

    public (string Token, DateTime ExpiresAtUtc) Create(string userId, string email, IEnumerable<string> roles)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.Add(settings.TokenLifetime);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim(RoleClaim, r)));

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(settings.SigningKey, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    /// <summary>Validation parameters matching the tokens this generator issues.</summary>
    public static TokenValidationParameters ValidationParameters(JwtSettings settings) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = settings.Issuer,
        ValidateAudience = true,
        ValidAudience = settings.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = settings.SigningKey,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
        RoleClaimType = RoleClaim,
        NameClaimType = EmailClaim,
    };
}
