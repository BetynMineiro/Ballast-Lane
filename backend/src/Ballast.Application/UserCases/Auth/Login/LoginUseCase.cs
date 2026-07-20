using Microsoft.AspNetCore.Identity;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.CrossCutting.Errors;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Auth.Login;

public class LoginUseCase(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IValidator<LoginRequest> loginValidator,
    IValidationErrorCollector errorCollector,
    IJwtTokenService jwtTokenService,
    ILoginResponseBuilder loginResponseBuilder,
    ILoginAlertNotificationService loginAlertNotification,
    IAuthMetrics authMetrics) : ILoginUseCase
{
    public async Task<LoginResponse?> ExecuteAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var validation = loginValidator.Validate(request);
        if (!validation.IsValid)
            return LoginValidationFailed(validation);

        var user = await userManager.FindByEmailAsync(request.Email).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return LoginFailed("Invalid email or password.", ErrorCodes.InvalidCredentials);
        if (user.AdminSuspendedAtUtc != null)
            return LoginFailed("Account suspended by administrator.", ErrorCodes.AccountSuspended);

        var result = await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true).WaitAsync(cancellationToken);
        if (result.IsLockedOut)
            return LoginFailed("Account is locked. Try again later or contact support.");
        if (!result.Succeeded)
            return LoginFailed("Invalid email or password.", ErrorCodes.InvalidCredentials);
        if (!user.EmailConfirmed)
            return LoginFailed("Confirm your email before signing in. Check your inbox or use Resend confirmation.", ErrorCodes.EmailNotConfirmed);

        var rememberMe = request.RememberMe is not false;
        var roles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken).ConfigureAwait(false);
        var tokenResult = jwtTokenService.GenerateToken(user, roles, rememberMe);
        authMetrics.RecordAuthOperation(AuthMetricsOperations.Login, true);
        var response = await loginResponseBuilder.BuildAndPersistAsync(
            user,
            tokenResult,
            request.DeviceId,
            request.DeviceName,
            rememberMe,
            cancellationToken: cancellationToken);
        await loginAlertNotification.NotifyNewLoginAsync(
            user.Email,
            user.Id,
            response.SessionId,
            request.DeviceName,
            request.DeviceId,
            cancellationToken);
        return response;
    }

    private LoginResponse? LoginValidationFailed(ValidationResult validation)
    {
        foreach (var error in validation.Errors)
            errorCollector.AddError(error);
        authMetrics.RecordAuthOperation(AuthMetricsOperations.Login, false);
        return null;
    }

    private LoginResponse? LoginFailed(string message, string? code = null)
    {
        errorCollector.AddError(message, code);
        authMetrics.RecordAuthOperation(AuthMetricsOperations.Login, false);
        return null;
    }
}
