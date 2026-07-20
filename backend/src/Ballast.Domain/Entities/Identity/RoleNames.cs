namespace Ballast.Domain.Entities.Identity;

/// <summary>
/// Well-known role names. Roles are stored in AspNetRoles (seed-managed). Admin = full access; Client = default role
/// assigned to new users (marked via IsDefaultForNewUsers).
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";

    /// <summary>Default role assigned to new users when none is specified (marked IsDefaultForNewUsers in DB).</summary>
    public const string Client = "Client";

    /// <summary>Alias for the default-role provider — points at <see cref="Client"/>.</summary>
    public const string Default = Client;
}
