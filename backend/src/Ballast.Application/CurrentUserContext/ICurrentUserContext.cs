namespace Ballast.Application.CurrentUserContext;

/// <summary>
/// Scoped context with the current request user (id + roles from the validated JWT). Used by use cases and
/// services to get the acting user id and admin flag.
/// </summary>
public interface ICurrentUserContext
{
    /// <summary>User id from the token (sub / NameIdentifier claim). Null when not authenticated.</summary>
    Guid? UserId { get; }

    /// <summary>Current role from the token. Null when not authenticated or no role.</summary>
    string? Role { get; }

    /// <summary>True when the user has the Admin role.</summary>
    bool IsAdmin { get; }
}
