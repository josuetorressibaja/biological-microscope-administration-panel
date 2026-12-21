using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Identity;

public class JwtTokenGeneratorTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static JwtSettings Settings(string? key = "test-signing-key-that-is-long-enough-1234") =>
        JwtSettings.FromConfiguration(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = key, ["Jwt:TokenLifetimeMinutes"] = "60" })
            .Build());

    [Fact]
    public void Create_IncludesSubjectEmailAndRoles()
    {
        // Arrange
        var generator = new JwtTokenGenerator(Settings(), new FixedTime(Now));

        // Act
        var (token, _) = generator.Create("user-1", "a@test.local", ["Admin", "Viewer"]);

        // Assert
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("user-1", jwt.Subject);
        Assert.Equal("a@test.local", jwt.Claims.Single(c => c.Type == JwtTokenGenerator.EmailClaim).Value);
        Assert.Equal(["Admin", "Viewer"], jwt.Claims.Where(c => c.Type == JwtTokenGenerator.RoleClaim).Select(c => c.Value));
    }

    [Fact]
    public void Create_ExpiresAfterConfiguredLifetime()
    {
        // Arrange
        var generator = new JwtTokenGenerator(Settings(), new FixedTime(Now));

        // Act
        var (_, expires) = generator.Create("user-1", "a@test.local", []);

        // Assert
        Assert.Equal(Now.UtcDateTime.AddMinutes(60), expires);
    }

    [Fact]
    public void Create_TokenValidatesWithMatchingParameters()
    {
        // Arrange
        var settings = Settings();
        var generator = new JwtTokenGenerator(settings, TimeProvider.System);
        var (token, _) = generator.Create("user-1", "a@test.local", ["Viewer"]);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        // Act
        var principal = handler.ValidateToken(token, JwtTokenGenerator.ValidationParameters(settings), out _);

        // Assert
        Assert.True(principal.IsInRole("Viewer"));
        Assert.Equal("a@test.local", principal.Identity!.Name);
    }

    [Fact]
    public void Create_TokenFromAnotherKey_FailsValidation()
    {
        // Arrange
        var (token, _) = new JwtTokenGenerator(Settings("another-signing-key-that-is-long-enough-99"), TimeProvider.System)
            .Create("user-1", "a@test.local", []);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        // Act & Assert
        Assert.ThrowsAny<Exception>(() =>
            handler.ValidateToken(token, JwtTokenGenerator.ValidationParameters(Settings()), out _));
    }

    [Fact]
    public void FromConfiguration_ShortKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Settings("too-short"));
    }

    [Fact]
    public void FromConfiguration_NoKey_GeneratesOne()
    {
        // Act
        var settings = Settings(key: null);

        // Assert
        Assert.True(settings.KeyWasGenerated);
        Assert.True(settings.SigningKey.KeySize >= JwtSettings.MinKeyBytes * 8);
    }
}
