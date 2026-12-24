using Microsoft.Extensions.Logging.Abstractions;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Identity;

public class IdentitySeederTests
{
    private static Dictionary<string, string?> Accounts() => new()
    {
        ["Auth:Admin:Email"] = "admin@test.local",
        ["Auth:Admin:Password"] = "Admin1234",
        ["Auth:DemoViewer:Email"] = "viewer@test.local",
        ["Auth:DemoViewer:Password"] = "Viewer1234",
    };

    [Fact]
    public async Task SeedAsync_ConfiguredAccounts_CreatesUsersInTheirRoles()
    {
        // Arrange
        using var host = new IdentityTestHost(Accounts());

        // Act
        await IdentitySeeder.SeedAsync(host.Services, host.Configuration, NullLogger.Instance);

        // Assert
        var admin = await host.Users.FindByEmailAsync("admin@test.local");
        var viewer = await host.Users.FindByEmailAsync("viewer@test.local");
        Assert.True(await host.Users.IsInRoleAsync(admin!, Roles.Admin));
        Assert.True(await host.Users.IsInRoleAsync(viewer!, Roles.Viewer));
        Assert.False(await host.Users.IsInRoleAsync(viewer!, Roles.Admin));
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicateUsers()
    {
        // Arrange
        using var host = new IdentityTestHost(Accounts());
        await IdentitySeeder.SeedAsync(host.Services, host.Configuration, NullLogger.Instance);

        // Act
        await IdentitySeeder.SeedAsync(host.Services, host.Configuration, NullLogger.Instance);

        // Assert
        Assert.Equal(2, host.Users.Users.Count());
    }

    [Fact]
    public async Task SeedAsync_NoAccountsConfigured_CreatesRolesOnly()
    {
        // Arrange
        using var host = new IdentityTestHost();

        // Act
        await IdentitySeeder.SeedAsync(host.Services, host.Configuration, NullLogger.Instance);

        // Assert
        Assert.Empty(host.Users.Users);
    }
}
