using System.Security.Claims;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Tests.Unit.Handlers.Auth;

public class GetCurrentUserHandlerTests
{
    [Fact]
    public void Handle_ReturnsEmailAndRolesFromToken()
    {
        // Arrange
        var identity = new ClaimsIdentity(
            [new Claim("email", "admin@test.local"), new Claim("role", "Admin"), new Claim("role", "Viewer")],
            authenticationType: "Bearer", nameType: "email", roleType: "role");

        // Act
        var result = GetCurrentUserHandler.Handle(new ClaimsPrincipal(identity));

        // Assert
        Assert.Equal("admin@test.local", result.Value!.Email);
        Assert.Equal(["Admin", "Viewer"], result.Value.Roles);
    }
}
