using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

/// <summary>Media tokens are JWTs with their own audience, so they are not accepted by the API, nor the other way around.</summary>
internal sealed class MediaTokenService(JwtSettings settings, TimeProvider clock) : IMediaTokenService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly string _audience = settings.Audience + "/media";

    public MediaToken Create()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.Add(Lifetime);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: _audience,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(settings.SigningKey, SecurityAlgorithms.HmacSha256));
        return new MediaToken(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public bool IsValid(string? token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        var parameters = JwtTokenGenerator.ValidationParameters(settings);
        parameters.ValidAudience = _audience;
        try
        {
            new JwtSecurityTokenHandler().ValidateToken(token, parameters, out _);
            return true;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return false;
        }
    }
}
