using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users;

/// <summary>User data for list and get (user management).</summary>
public record UserDto(
    Guid Id,
    string Email,
    string? UserName,
    string? PhoneNumber,
    bool PhoneNumberConfirmed,
    IReadOnlyList<string> Roles,
    bool IsActive,
    bool IsLocked,
    bool IsAdminSuspended,
    bool MustResetPassword,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

/// <summary>Request to create a user (admin only). Created with EmailConfirmed = true.</summary>
public record CreateUserRequest
{
    public string Email { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    /// <summary>Roles to assign on creation. Null or empty → default role.</summary>
    public IReadOnlyList<string>? Roles { get; init; }
}

/// <summary>Request to update user profile. Does not update Email or Password. Role can only be changed by Admin.</summary>
public record UpdateUserRequest
{
    public string? UserName { get; init; }
    public string? PhoneNumber { get; init; }
    /// <summary>Full set of roles to assign (replaces existing). Null = no role change. Empty = remove all roles.</summary>
    public IReadOnlyList<string>? Roles { get; init; }
    /// <summary>Admin-only. When true, marks the user with MustResetPassword; a false→true flip revokes active refresh tokens.</summary>
    public bool? MustResetPassword { get; init; }
}

/// <summary>Body for PUT /v1/ballast/users/me. Only userName and phoneNumber.</summary>
public record UpdateMeRequest
{
    public string? UserName { get; init; }
    public string? PhoneNumber { get; init; }
}

/// <summary>Request to change password. Admin: only NewPassword. Self: CurrentPassword + NewPassword.</summary>
public record ChangePasswordRequest
{
    public string? CurrentPassword { get; init; }
    public string NewPassword { get; init; } = string.Empty;
}

/// <summary>Identity lockout: user cannot sign in until lockout end passes or an admin clears it.</summary>
public static class ApplicationUserLockout
{
    public static bool IsLockedOut(ApplicationUser user) =>
        user.LockoutEnabled
        && user.LockoutEnd.HasValue
        && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
}
