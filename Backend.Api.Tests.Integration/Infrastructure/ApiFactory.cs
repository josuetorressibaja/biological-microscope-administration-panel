using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

/// <summary>
/// Runs the real API (all middleware, EF Core migrations, Identity, JWT) against a throwaway
/// PostgreSQL container. Shared by every test in the "api" collection.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@it.local";
    public const string AdminPassword = "Admin1234";
    public const string ViewerEmail = "viewer@it.local";
    public const string ViewerPassword = "Viewer1234";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .Build();

    public string AdminToken { get; private set; } = "";
    public string ViewerToken { get; private set; } = "";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Uploaded files are written under the working directory; serve static files from there too.
        builder.UseContentRoot(Directory.GetCurrentDirectory());
        builder.UseSetting("ConnectionStrings:DefaultConnection", _database.GetConnectionString());
        builder.UseSetting("DisableHttpsRedirect", "true");
        builder.UseSetting("Jwt:Key", "integration-tests-signing-key-0123456789abcdef");
        builder.UseSetting("Auth:Admin:Email", AdminEmail);
        builder.UseSetting("Auth:Admin:Password", AdminPassword);
        builder.UseSetting("Auth:DemoViewer:Email", ViewerEmail);
        builder.UseSetting("Auth:DemoViewer:Password", ViewerPassword);
        builder.UseSetting("Auth:LoginAttemptsPerMinute", "1000");
    }

    /// <summary>Uploads go to the local disk by default.</summary>
    public virtual async Task InitializeAsync()
    {
        await _database.StartAsync();
        using var client = CreateClient();
        AdminToken = await LoginAsync(client, AdminEmail, AdminPassword);
        ViewerToken = await LoginAsync(client, ViewerEmail, ViewerPassword);
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAllAsync();

    protected virtual async Task DisposeAllAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>Files in storage that belong to the upload with the given name: original, thumbnail and tiles.</summary>
    public virtual Task<int> CountStoredFilesAsync(string name)
    {
        var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        return Task.FromResult(Directory.Exists(uploads)
            ? Directory.GetFiles(uploads, "*", SearchOption.AllDirectories).Count(path => path.Contains(name))
            : 0);
    }

    public HttpClient CreateClient(string? token)
    {
        var client = CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient AdminClient() => CreateClient(AdminToken);
    public HttpClient ViewerClient() => CreateClient(ViewerToken);

    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
