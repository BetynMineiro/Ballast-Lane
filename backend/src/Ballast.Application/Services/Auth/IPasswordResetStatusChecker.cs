namespace Ballast.Application.Services.Auth;

/// <summary>Per-request check on whether a user's <c>MustResetPassword</c> flag is set.</summary>
public interface IPasswordResetStatusChecker
{
    /// <summary>
    /// Returns <c>true</c> when the user's <c>MustResetPassword</c> flag is set. Returns <c>false</c> when the
    /// flag is clear, the user doesn't exist, or the store is unreachable (fail open).
    /// </summary>
    Task<bool> RequiresResetAsync(Guid userId, CancellationToken cancellationToken = default);
}
