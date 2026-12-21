using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Identity;

/// <summary>Real ASP.NET Core Identity on an in-memory SQLite database, configured like production.</summary>
internal sealed class IdentityTestHost : IDisposable
{
    public const string Password = "Password123";
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public IServiceProvider Services => _scope.ServiceProvider;
    public IConfiguration Configuration { get; }
    public UserManager<IdentityUser> Users => Services.GetRequiredService<UserManager<IdentityUser>>();

    public IdentityTestHost(Dictionary<string, string?>? settings = null)
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        Configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Configuration);
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        services.AddIdentityCore<IdentityUser>(IdentityConfiguration.Configure)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddSingleton(JwtSettings.FromConfiguration(Configuration));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<JwtTokenGenerator>();
        services.AddScoped<IdentityAuthService>();

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
        Services.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }

    public IdentityAuthService AuthService => Services.GetRequiredService<IdentityAuthService>();

    public async Task<IdentityUser> CreateUserAsync(string email, params string[] roles)
    {
        var roleManager = Services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

        var user = new IdentityUser { UserName = email, Email = email };
        var result = await Users.CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
        foreach (var role in roles) await Users.AddToRoleAsync(user, role);
        return user;
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
        _connection.Dispose();
    }
}
