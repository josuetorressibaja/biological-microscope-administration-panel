namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Security;

/// <summary>Application roles. Admins can modify the collection; viewers can only browse it.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Viewer = "Viewer";

    public static readonly IReadOnlyList<string> All = [Admin, Viewer];
}
