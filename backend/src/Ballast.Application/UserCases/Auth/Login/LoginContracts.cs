namespace Ballast.Application.UserCases.Auth.Login;

/// <summary>Request for login (email + password). Optional device info for session list/revoke.</summary>
public record LoginRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? DeviceId { get; init; }
    public string? DeviceName { get; init; }

    /// <summary>When false, refresh token TTL is shorter (Jwt:RefreshTokenExpirationSessionDays). Omit/null means true.</summary>
    public bool? RememberMe { get; init; }
}

/// <summary>
/// Response after successful login (JWT, refresh token and metadata). Also used for refresh.
/// SessionId identifies this session for "my sessions" list and revoke.
/// </summary>
public record LoginResponse(
    string AccessToken,
    string? RefreshToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    DateTime? RefreshTokenExpiresAtUtc,
    Guid UserId,
    string Email,
    Guid SessionId,
    // True when ApplicationUser.MustResetPassword is set. Login still succeeds; clients route to the
    // force-change screen and call the change-password endpoint. The flag clears once a new password lands.
    bool RequiresPasswordReset = false);

public interface ILoginUseCase
{
    Task<LoginResponse?> ExecuteAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
