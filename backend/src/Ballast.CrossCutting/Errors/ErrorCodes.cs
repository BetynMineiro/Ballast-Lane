namespace Ballast.CrossCutting.Errors;

/// <summary>
/// Stable, language-agnostic identifiers for EXPECTED/handled domain errors. The string VALUE is the
/// contract shared with the frontend's translated error catalog: the client resolves the code to a
/// localized message and falls back to the backend's English <c>Messages</c> text when the code is
/// absent or unmapped. Never rename or repurpose a code once shipped — add a new one instead.
/// </summary>
public static class ErrorCodes
{
    // ── Auth (RefreshTokenUseCase / ResetPasswordUseCase) ──
    public const string RefreshTokenInvalid = "RefreshTokenInvalid";
    public const string UserNotFound = "UserNotFound";
    public const string AccountSuspended = "AccountSuspended";
    public const string ResetCodeInvalid = "ResetCodeInvalid";
    public const string EmailNotConfirmed = "EmailNotConfirmed";
    public const string InvalidCredentials = "InvalidCredentials";
}
