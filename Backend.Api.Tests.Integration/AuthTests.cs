using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory api)
{
    [Fact]
    public async Task Health_DatabaseReachable_ReturnsOk()
    {
        var response = await api.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/groups")]
    [InlineData("/api/boxes")]
    [InlineData("/api/slides")]
    [InlineData("/api/auth/me")]
    public async Task ProtectedEndpoint_WithoutToken_Returns401(string url)
    {
        var response = await api.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ValidAdmin_ReturnsTokenWithAdminRole()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.AdminEmail, ApiFactory.AdminPassword));

        var body = await response.ReadAsync<LoginResponse>();
        Assert.Equal(ApiFactory.AdminEmail, body.Email);
        Assert.Equal(["Admin"], body.Roles);
        Assert.True(body.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.ViewerEmail, "not-the-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_MissingFields_Returns400()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("", ""));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DemoLogin_Configured_ReturnsViewerToken()
    {
        var client = api.CreateClient();

        var options = await client.GetFromJsonAsync<Dictionary<string, bool>>("/api/auth/options");
        var login = await (await client.PostAsync("/api/auth/demo-login", null)).ReadAsync<LoginResponse>();

        Assert.True(options!["demoLoginEnabled"]);
        Assert.Equal(ApiFactory.ViewerEmail, login.Email);
        Assert.Equal(["Viewer"], login.Roles);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsUserAndRoles()
    {
        var me = await api.ViewerClient().GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");

        Assert.Equal(ApiFactory.ViewerEmail, me!.Email);
        Assert.Equal(["Viewer"], me.Roles);
    }

    [Fact]
    public async Task TamperedToken_Returns401()
    {
        var response = await api.CreateClient(api.AdminToken[..^4] + "AAAA").GetAsync("/api/groups");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_TooManyAttempts_Returns429()
    {
        // Own host with a tiny limit, so the shared host's logins are unaffected.
        await using var strict = api.WithWebHostBuilder(b => b.UseSetting("Auth:LoginAttemptsPerMinute", "2"));
        var client = strict.CreateClient();
        var wrong = new LoginRequest(ApiFactory.AdminEmail + ".x", "nope");

        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
            codes.Add((await client.PostAsJsonAsync("/api/auth/login", wrong)).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], codes);
    }
}
