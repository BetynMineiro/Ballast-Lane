namespace Ballast.Application.Interfaces.Auth;

/// <summary>Records business metrics for auth operations (login, register, refresh, etc.).</summary>
public interface IAuthMetrics
{
    void RecordAuthOperation(string operation, bool success);
}

/// <summary>Operation names for auth metrics.</summary>
public static class AuthMetricsOperations
{
    public const string Login = "login";
    public const string Register = "register";
    public const string Refresh = "refresh";
    public const string ForgotPassword = "forgot_password";
    public const string ResetPassword = "reset_password";
    public const string ConfirmEmail = "confirm_email";
}

/// <summary>Stores and validates one-time email confirmation codes. Used after registration.</summary>
public interface IEmailConfirmationTokenStore
{
    Task SaveAsync(Guid userId, string code, DateTime expiresAtUtc, CancellationToken cancellationToken = default);
    Task<bool> ValidateAndConsumeAsync(Guid userId, string code, CancellationToken cancellationToken = default);
    Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>Stores and validates one-time password reset codes. Used for the "forgot password" flow.</summary>
public interface IPasswordResetCodeStore
{
    Task SaveAsync(Guid userId, string code, DateTime expiresAtUtc, CancellationToken cancellationToken = default);
    /// <summary>Validates code for the user identified by email; returns userId if valid and not expired, then consumes it.</summary>
    Task<Guid?> ValidateAndConsumeAsync(string email, string code, CancellationToken cancellationToken = default);
    Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Looks up whether the user behind an incoming access token has been revoked since the token was issued
/// (soft-deleted or admin-suspended). Called from the <c>OnTokenValidated</c> hook of JwtBearer.
/// </summary>
public interface IUserRevocationCheck
{
    /// <summary>True when the user is still valid (not deleted / not suspended). False to short-circuit JwtBearer.</summary>
    Task<bool> IsValidAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Raises a user-facing security alert when the platform takes a protective action on an account
/// (e.g. revoking all sessions after refresh-token reuse). Best-effort by contract; never throws.
/// </summary>
public interface ISecurityAlertNotifier
{
    Task NotifySessionsRevokedAsync(Guid userId, string reason, CancellationToken cancellationToken = default);
}
