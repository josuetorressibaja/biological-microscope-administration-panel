using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Identity;

public class MediaTokenServiceTests
{
    private static readonly JwtSettings Settings = new()
    {
        SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("unit-tests-signing-key-0123456789abcdef")),
    };

    private sealed class ClockAt(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void IsValid_FreshToken_ReturnsTrue()
    {
        var service = new MediaTokenService(Settings, TimeProvider.System);
        Assert.True(service.IsValid(service.Create().Token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-token")]
    public void IsValid_Garbage_ReturnsFalse(string? token) =>
        Assert.False(new MediaTokenService(Settings, TimeProvider.System).IsValid(token));

    [Fact]
    public void IsValid_ExpiredToken_ReturnsFalse()
    {
        var past = new MediaTokenService(Settings, new ClockAt(DateTimeOffset.UtcNow - MediaTokenService.Lifetime - TimeSpan.FromMinutes(5)));
        Assert.False(past.IsValid(past.Create().Token));
    }

    [Fact]
    public void ApiAndMediaTokens_AreNotInterchangeable()
    {
        var media = new MediaTokenService(Settings, TimeProvider.System);
        var apiToken = new JwtTokenGenerator(Settings, TimeProvider.System).Create("1", "a@b.c", ["Admin"]).Token;

        Assert.False(media.IsValid(apiToken));
        Assert.ThrowsAny<SecurityTokenException>(() => new JwtSecurityTokenHandler().ValidateToken(
            media.Create().Token, JwtTokenGenerator.ValidationParameters(Settings), out _));
    }
}
