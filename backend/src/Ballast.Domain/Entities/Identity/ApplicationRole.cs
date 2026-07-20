using Microsoft.AspNetCore.Identity;

namespace Ballast.Domain.Entities.Identity;

/// <summary>
/// Application role for ASP.NET Core Identity. When <see cref="IsDefaultForNewUsers"/> is true, new users get this role when none is specified.
/// </summary>
public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() { }

    public ApplicationRole(string name) : base(name) { }

    /// <summary>When true, this role is assigned to new users when no role is provided.</summary>
    public bool IsDefaultForNewUsers { get; set; }
}
