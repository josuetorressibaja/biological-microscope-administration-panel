using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

/// <summary>JWT signing settings, read from the "Jwt" configuration section.</summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public const int MinKeyBytes = 32;

    public string Issuer { get; init; } = "biomicroscope-admin";
    public string Audience { get; init; } = "biomicroscope-admin";
    public TimeSpan TokenLifetime { get; init; } = TimeSpan.FromHours(8);
    public required SymmetricSecurityKey SigningKey { get; init; }

    /// <summary>True when no key was configured and a random one was generated for this process.</summary>
    public bool KeyWasGenerated { get; init; }

    /// <summary>
    /// Builds the settings from configuration. Without a configured Jwt:Key a random key is
    /// generated, which works but invalidates every issued token when the process restarts.
    /// </summary>
    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var key = section["Key"];
        var generated = string.IsNullOrWhiteSpace(key);
        var keyBytes = generated ? RandomNumberGenerator.GetBytes(MinKeyBytes * 2) : Encoding.UTF8.GetBytes(key!);

        if (keyBytes.Length < MinKeyBytes)
            throw new InvalidOperationException($"Jwt:Key must be at least {MinKeyBytes} bytes long.");

        return new JwtSettings
        {
            Issuer = section["Issuer"] ?? "biomicroscope-admin",
            Audience = section["Audience"] ?? "biomicroscope-admin",
            TokenLifetime = TimeSpan.FromMinutes(section.GetValue("TokenLifetimeMinutes", 480)),
            SigningKey = new SymmetricSecurityKey(keyBytes),
            KeyWasGenerated = generated,
        };
    }
}
