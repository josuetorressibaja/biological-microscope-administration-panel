using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Tests.Unit.Handlers.Auth;

public class LoginHandlerTests
{
    private const string Email = "admin@test.local";
    private const string Password = "Admin1234";

    private static readonly AuthResult Success =
        new("token", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), Email, ["Admin"]);

    [Fact]
    public async Task HandleAsync_ValidCredentials_ReturnsOkWithToken()
    {
        // Arrange
        var service = new Mock<IAuthService>();
        service.Setup(s => s.LoginAsync(Email, Password)).ReturnsAsync(Success);

        // Act
        var result = await LoginHandler.HandleAsync(new LoginRequest(Email, Password), service.Object);

        // Assert
        var ok = Assert.IsType<Ok<LoginResponse>>(result.Result);
        Assert.Equal("token", ok.Value!.AccessToken);
        Assert.Equal(["Admin"], ok.Value.Roles);
    }

    [Fact]
    public async Task HandleAsync_WrongCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var service = new Mock<IAuthService>();
        service.Setup(s => s.LoginAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((AuthResult?)null);

        // Act
        var result = await LoginHandler.HandleAsync(new LoginRequest(Email, "wrong"), service.Object);

        // Assert
        Assert.IsType<UnauthorizedHttpResult>(result.Result);
    }

    [Fact]
    public async Task HandleAsync_EmailWithSpaces_IsTrimmedBeforeLogin()
    {
        // Arrange
        var service = new Mock<IAuthService>();
        service.Setup(s => s.LoginAsync(Email, Password)).ReturnsAsync(Success);

        // Act
        var result = await LoginHandler.HandleAsync(new LoginRequest($"  {Email} ", Password), service.Object);

        // Assert
        Assert.IsType<Ok<LoginResponse>>(result.Result);
    }

    [Fact]
    public async Task HandleAsync_MissingFields_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var service = new Mock<IAuthService>();

        // Act
        var result = await LoginHandler.HandleAsync(new LoginRequest("", " "), service.Object);

        // Assert
        var badRequest = Assert.IsType<BadRequest<ErrorResponse>>(result.Result);
        Assert.Equal(2, badRequest.Value!.Errors.Count);
        service.Verify(s => s.LoginAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}
