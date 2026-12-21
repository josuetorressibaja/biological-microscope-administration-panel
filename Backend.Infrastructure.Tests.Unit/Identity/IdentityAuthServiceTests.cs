using UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Identity;

public class IdentityAuthServiceTests
{
    private const string AdminEmail = "admin@test.local";
    private const string ViewerEmail = "viewer@test.local";

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenWithUserRoles()
    {
        // Arrange
        using var host = new IdentityTestHost();
        await host.CreateUserAsync(AdminEmail, Roles.Admin);

        // Act
        var result = await host.AuthService.LoginAsync(AdminEmail, IdentityTestHost.Password);

        // Assert
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal(AdminEmail, result.Email);
        Assert.Equal([Roles.Admin], result.Roles);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsNull()
    {
        // Arrange
        using var host = new IdentityTestHost();
        await host.CreateUserAsync(AdminEmail, Roles.Admin);

        // Act
        var result = await host.AuthService.LoginAsync(AdminEmail, "wrong-password");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ReturnsNull()
    {
        // Arrange
        using var host = new IdentityTestHost();

        // Act
        var result = await host.AuthService.LoginAsync("nobody@test.local", IdentityTestHost.Password);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_TooManyFailures_LocksOutEvenWithCorrectPassword()
    {
        // Arrange
        using var host = new IdentityTestHost();
        await host.CreateUserAsync(AdminEmail, Roles.Admin);
        for (var i = 0; i < IdentityConfiguration.MaxFailedAccessAttempts; i++) await host.AuthService.LoginAsync(AdminEmail, "wrong-password");

        // Act
        var result = await host.AuthService.LoginAsync(AdminEmail, IdentityTestHost.Password);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsDemoViewerAsync_NotConfigured_IsDisabledAndReturnsNull()
    {
        // Arrange
        using var host = new IdentityTestHost();

        // Act
        var result = await host.AuthService.LoginAsDemoViewerAsync();

        // Assert
        Assert.False(host.AuthService.IsDemoLoginEnabled);
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsDemoViewerAsync_ConfiguredViewer_ReturnsViewerToken()
    {
        // Arrange
        using var host = new IdentityTestHost(new() { ["Auth:DemoViewer:Email"] = ViewerEmail });
        await host.CreateUserAsync(ViewerEmail, Roles.Viewer);

        // Act
        var result = await host.AuthService.LoginAsDemoViewerAsync();

        // Assert
        Assert.True(host.AuthService.IsDemoLoginEnabled);
        Assert.NotNull(result);
        Assert.Equal([Roles.Viewer], result.Roles);
    }

    [Fact]
    public async Task LoginAsDemoViewerAsync_ConfiguredAccountIsAdmin_ReturnsNull()
    {
        // Arrange
        using var host = new IdentityTestHost(new() { ["Auth:DemoViewer:Email"] = AdminEmail });
        await host.CreateUserAsync(AdminEmail, Roles.Admin);

        // Act
        var result = await host.AuthService.LoginAsDemoViewerAsync();

        // Assert
        Assert.Null(result);
    }
}
