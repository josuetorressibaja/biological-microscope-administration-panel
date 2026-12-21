using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Auth;
using UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Tests.Unit.Handlers.Auth;

public class DemoLoginHandlerTests
{
    [Fact]
    public async Task HandleAsync_DemoAccountAvailable_ReturnsOkWithViewerToken()
    {
        // Arrange
        var service = new Mock<IAuthService>();
        service.Setup(s => s.LoginAsDemoViewerAsync())
            .ReturnsAsync(new AuthResult("token", DateTime.UtcNow.AddHours(1), "viewer@test.local", ["Viewer"]));

        // Act
        var result = await DemoLoginHandler.HandleAsync(service.Object);

        // Assert
        var ok = Assert.IsType<Ok<LoginResponse>>(result.Result);
        Assert.Equal(["Viewer"], ok.Value!.Roles);
    }

    [Fact]
    public async Task HandleAsync_NoDemoAccount_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IAuthService>();
        service.Setup(s => s.LoginAsDemoViewerAsync()).ReturnsAsync((AuthResult?)null);

        // Act
        var result = await DemoLoginHandler.HandleAsync(service.Object);

        // Assert
        Assert.IsType<NotFound>(result.Result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetAuthOptions_ReflectsWhetherDemoLoginIsEnabled(bool enabled)
    {
        // Arrange
        var service = new Mock<IAuthService>();
        service.SetupGet(s => s.IsDemoLoginEnabled).Returns(enabled);

        // Act
        var result = GetAuthOptionsHandler.Handle(service.Object);

        // Assert
        Assert.Equal(enabled, result.Value!.DemoLoginEnabled);
    }
}
