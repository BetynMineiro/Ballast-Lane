using Microsoft.AspNetCore.Identity;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Errors;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Auth.ResetPassword;

/// <summary>Request to reset password using the code received by email.</summary>
public record ResetPasswordRequest
{
    public string Email { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string NewPassword { get; init; } = string.Empty;
}

/// <summary>Resets the user's password using the emailed code. The code is consumed and must not be expired.</summary>
public interface IResetPasswordUseCase
{
    Task<bool> ExecuteAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Password reset via email code: on success revokes all refresh-token sessions for the user.</summary>
public class ResetPasswordUseCase(
    IPasswordResetCodeStore codeStore,
    UserManager<ApplicationUser> userManager,
    IValidator<ResetPasswordRequest> validator,
    IValidationErrorCollector errorCollector,
    IAuthMetrics authMetrics,
    IRefreshTokenStore refreshTokenStore,
    INotificationService notificationService) : IResetPasswordUseCase
{
    public async Task<bool> ExecuteAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ResetPassword, false);
            return false;
        }

        var userId = await codeStore.ValidateAndConsumeAsync(request.Email.Trim(), request.Code.Trim(), cancellationToken);
        if (userId == null)
        {
            errorCollector.AddError("Invalid or expired code. Please request a new one.", ErrorCodes.ResetCodeInvalid);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ResetPassword, false);
            return false;
        }

        var user = await userManager.FindByIdAsync(userId.Value.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
        {
            errorCollector.AddError("User not found.", ErrorCodes.UserNotFound);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ResetPassword, false);
            return false;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user).WaitAsync(cancellationToken);
        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword).WaitAsync(cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors)
                errorCollector.AddError(err.Description);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ResetPassword, false);
            return false;
        }
        user.MustResetPassword = false;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        await refreshTokenStore.RevokeAllForUserAsync(userId.Value, cancellationToken);

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            await notificationService.NotifyAsync(
                new NotificationEvent(
                    NotificationKind.PasswordChanged,
                    new List<NotificationRecipient> { new(null, user.Email, null) },
                    new Dictionary<string, string> { ["changedAt"] = DateTime.UtcNow.ToString("O") }),
                cancellationToken);
        }

        authMetrics.RecordAuthOperation(AuthMetricsOperations.ResetPassword, true);
        return true;
    }
}
