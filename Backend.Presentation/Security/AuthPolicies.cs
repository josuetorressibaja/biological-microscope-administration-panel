using Microsoft.AspNetCore.Authorization;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Security;

/// <summary>Authorization policies used by the API endpoints.</summary>
public static class AuthPolicies
{
    /// <summary>Browse the collection: any signed-in user.</summary>
    public const string CanRead = nameof(CanRead);

    /// <summary>Create, edit and delete: admins only.</summary>
    public const string CanEdit = nameof(CanEdit);

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(CanRead, p => p.RequireRole(Roles.Admin, Roles.Viewer));
        options.AddPolicy(CanEdit, p => p.RequireRole(Roles.Admin));
    }
}
