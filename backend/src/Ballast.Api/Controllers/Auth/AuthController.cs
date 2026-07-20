using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Ballast.Application.UserCases.Auth.ConfirmEmail;
using Ballast.Application.UserCases.Auth.ForgotPassword;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.Application.UserCases.Auth.Logout;
using Ballast.Application.UserCases.Auth.Refresh;
using Ballast.Application.UserCases.Auth.Register;
using Ballast.Application.UserCases.Auth.ResendConfirmation;
using Ballast.Application.UserCases.Auth.ResetPassword;
using Ballast.Application.UserCases.Auth.Sessions;
using Ballast.CrossCutting.ResultObjects;
using Ballast.CrossCutting.Validation;
using Ballast.CrossCutting.Web;

namespace Ballast.Api.Controllers.Auth;

/// <summary>Authentication: login, register, refresh, password reset, email confirmation.</summary>
[ApiController]
[Route("v1/ballast/auth")]
[Produces("application/json")]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class AuthController(
    ILoginUseCase loginUseCase,
    IRegisterUseCase registerUseCase,
    IRefreshTokenUseCase refreshTokenUseCase,
    IForgotPasswordUseCase forgotPasswordUseCase,
    IResetPasswordUseCase resetPasswordUseCase,
    IConfirmEmailUseCase confirmEmailUseCase,
    IResendConfirmationUseCase resendConfirmationUseCase,
    ILogoutUseCase logoutUseCase,
    IReportUnauthorizedSessionFromLinkUseCase reportUnauthorizedSessionFromLinkUseCase,
    IValidationErrorCollector errorCollector) : ControllerBase
{
    /// <summary>Login with email and password. Returns JWT access and refresh tokens on success.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(Result<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<LoginResponse>>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await loginUseCase.ExecuteAsync(request, cancellationToken);
        if (response == null)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        IssueWebRefreshCookieIfApplicable(response);
        return Ok(Result<LoginResponse>.Ok(response));
    }

    /// <summary>Register a new user (email + userName + password). Assigns the Client role and sends a confirmation code.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(Result<RegisterResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<RegisterResponse>>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await registerUseCase.ExecuteAsync(request, cancellationToken);
        if (response == null)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return Ok(Result<RegisterResponse>.Ok(response));
    }

    /// <summary>Exchange a refresh token for new access and refresh tokens. One-time use.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(Result<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<LoginResponse>>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var refreshTokenFromCookie = RefreshTokenCookie.IsWebClient(Request) ? RefreshTokenCookie.Read(Request) : null;
        var rawRefreshToken = !string.IsNullOrWhiteSpace(request.RefreshToken)
            ? request.RefreshToken
            : refreshTokenFromCookie ?? string.Empty;
        var response = await refreshTokenUseCase.ExecuteAsync(request with { RefreshToken = rawRefreshToken }, cancellationToken);
        if (response == null)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        IssueWebRefreshCookieIfApplicable(response);
        return Ok(Result<LoginResponse>.Ok(response));
    }

    /// <summary>Sign out: revokes the given session's refresh token and clears the web refresh cookie. Anonymous — the session id in the body identifies what to revoke (the whole auth controller is [AllowAnonymous]).</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout([FromBody] LogoutRequest request, CancellationToken cancellationToken)
    {
        await logoutUseCase.ExecuteAsync(request.SessionId, cancellationToken);
        RefreshTokenCookie.Clear(Response);
        return NoContent();
    }

    /// <summary>Request a password reset code. Always returns 200 (no user enumeration).</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var ok = await forgotPasswordUseCase.ExecuteAsync(request, cancellationToken);
        if (!ok)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return Ok();
    }

    /// <summary>Reset password using the emailed code. One-time use; code must not be expired.</summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var ok = await resetPasswordUseCase.ExecuteAsync(request, cancellationToken);
        if (!ok)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return Ok();
    }

    /// <summary>Confirm email using the emailed code. One-time use.</summary>
    [HttpPost("confirm-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var ok = await confirmEmailUseCase.ExecuteAsync(request, cancellationToken);
        if (!ok)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return Ok();
    }

    /// <summary>Resend the email confirmation code. Silently succeeds for unknown/confirmed emails.</summary>
    [HttpPost("resend-confirmation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest request, CancellationToken cancellationToken)
    {
        var ok = await resendConfirmationUseCase.ExecuteAsync(request, cancellationToken);
        if (!ok)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return Ok();
    }

    /// <summary>From an email link: report that the sign-in was not you. Revokes the flagged session. Token is HMAC-signed.</summary>
    [HttpPost("report-unauthorized-from-link")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ReportUnauthorizedFromLink([FromBody] ReportUnauthorizedFromLinkRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return BadRequest(Result<object>.Fail("Token is required."));

        var result = await reportUnauthorizedSessionFromLinkUseCase.ExecuteAsync(request.Token, cancellationToken);
        return result switch
        {
            ReportUnauthorizedFromLinkResult.InvalidToken => BadRequest(Result<object>.Fail("Invalid or expired link.")),
            ReportUnauthorizedFromLinkResult.UserNotFound => NotFound(),
            _ => NoContent()
        };
    }

    private void IssueWebRefreshCookieIfApplicable(LoginResponse? response)
    {
        if (response is null) return;
        if (!RefreshTokenCookie.IsWebClient(Request)) return;
        if (string.IsNullOrWhiteSpace(response.RefreshToken)) return;
        if (!response.RefreshTokenExpiresAtUtc.HasValue) return;
        RefreshTokenCookie.Set(Response, response.RefreshToken, response.RefreshTokenExpiresAtUtc.Value);
    }
}
