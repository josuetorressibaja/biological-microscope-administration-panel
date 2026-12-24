using Microsoft.AspNetCore.Identity;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;

/// <summary>Password and lockout rules for user accounts, shared by the app and its tests.</summary>
public static class IdentityConfiguration
{
    public const int MaxFailedAccessAttempts = 5;

    public static void Configure(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = MaxFailedAccessAttempts;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    }
}
