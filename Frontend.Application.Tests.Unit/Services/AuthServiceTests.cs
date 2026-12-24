using Moq;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Repositories;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Services.Implementations;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Tests.Unit.Services;

public class AuthServiceTests
{
    private static readonly UserSession Session =
        new("token", DateTime.UtcNow.AddHours(1), "admin@test.local", ["Admin"]);

    private readonly Mock<IAuthRepository> _repository = new();
    private readonly Mock<ISessionStore> _sessions = new();
    private AuthService Service => new(_repository.Object, _sessions.Object);

    [Fact]
    public async Task LoginAsync_ValidCredentials_StoresSessionAndReturnsTrue()
    {
        // Arrange
        _repository.Setup(r => r.LoginAsync(new LoginDto("admin@test.local", "pw"))).ReturnsAsync(Session);

        // Act
        var ok = await Service.LoginAsync(" admin@test.local ", "pw");

        // Assert
        Assert.True(ok);
        _sessions.Verify(s => s.SetAsync(Session), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WrongCredentials_ReturnsFalseAndStoresNothing()
    {
        // Arrange
        _repository.Setup(r => r.LoginAsync(It.IsAny<LoginDto>())).ReturnsAsync((UserSession?)null);

        // Act
        var ok = await Service.LoginAsync("admin@test.local", "wrong");

        // Assert
        Assert.False(ok);
        _sessions.Verify(s => s.SetAsync(It.IsAny<UserSession>()), Times.Never);
    }

    [Fact]
    public async Task DemoLoginAsync_Available_StoresSession()
    {
        // Arrange
        _repository.Setup(r => r.DemoLoginAsync()).ReturnsAsync(Session);

        // Act
        var ok = await Service.DemoLoginAsync();

        // Assert
        Assert.True(ok);
        _sessions.Verify(s => s.SetAsync(Session), Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_ClearsSession()
    {
        // Act
        await Service.LogoutAsync();

        // Assert
        _sessions.Verify(s => s.ClearAsync(), Times.Once);
    }
}
