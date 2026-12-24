using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

/// <summary>
/// Creates the roles and the accounts configured under "Auth" (Auth:Admin and Auth:DemoViewer,
/// each with Email and Password). Existing accounts are left as they are, except that they are
/// put back in their role.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));
        }

        await EnsureUserAsync(users, configuration.GetSection("Auth:Admin"), Roles.Admin, logger);
        await EnsureUserAsync(users, configuration.GetSection("Auth:DemoViewer"), Roles.Viewer, logger);

        if (!(await users.GetUsersInRoleAsync(Roles.Admin)).Any())
            logger.LogWarning("No admin account exists. Set Auth:Admin:Email and Auth:Admin:Password to create one.");
    }

    private static async Task EnsureUserAsync(
        UserManager<IdentityUser> users, IConfigurationSection section, string role, ILogger logger)
    {
        var email = section["Email"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                logger.LogError("Could not create {Role} account {Email}: {Errors}", role, email,
                    string.Join("; ", created.Errors.Select(e => e.Description)));
                return;
            }
            logger.LogInformation("Created {Role} account {Email}", role, email);
        }

        if (!await users.IsInRoleAsync(user, role))
            await users.AddToRoleAsync(user, role);
    }
}
