using Microsoft.AspNetCore.Identity;

namespace Ballast.Domain.Entities.Identity;

/// <summary>
/// Application user extending ASP.NET Core Identity with audit timestamps.
/// Soft delete: when <see cref="DeletedAtUtc"/> is set, the user is excluded from lists and cannot login; admin can restore.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>When set, user is soft-deleted (excluded from queries, cannot login). Admin can restore by clearing this.</summary>
    public DateTime? DeletedAtUtc { get; set; }

    /// <summary>When set, admin suspended the account; user cannot sign in until cleared (resume).</summary>
    public DateTime? AdminSuspendedAtUtc { get; set; }

    /// <summary>When true, password login and refresh surface a force-change flag until the password is reset.</summary>
    public bool MustResetPassword { get; set; }
}
