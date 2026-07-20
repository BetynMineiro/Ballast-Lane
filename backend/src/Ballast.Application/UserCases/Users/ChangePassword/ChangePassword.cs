using Microsoft.AspNetCore.Identity;
using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.ChangePassword;

public enum ChangePasswordResult { Success, NotFound, Forbidden, ValidationFailed }

/// <summary>Changes password for a user. Self requires current password; admin only needs the new password.</summary>
public interface IChangePasswordUseCase
{
    Task<ChangePasswordResult> ExecuteAsync(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}

public class ChangePasswordUseCase(
    UserManager<ApplicationUser> userManager,
    IValidator<ChangePasswordRequest> validator,
    IValidationErrorCollector errorCollector,
    ICurrentUserContext currentUser,
    IRefreshTokenStore refreshTokenStore,
    INotificationService notificationService) : IChangePasswordUseCase
{
    public async Task<ChangePasswordResult> ExecuteAsync(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId != id && !currentUser.IsAdmin)
            return ChangePasswordResult.Forbidden;

        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return ChangePasswordResult.ValidationFailed;
        }

        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return ChangePasswordResult.NotFound;

        var isSelf = currentUser.UserId == id;
        // Force-reset carve-out: skip current-password proof when MustResetPassword is set (already proven via login).
        if (isSelf && !user.MustResetPassword)
        {
            var selfError = await ValidateCurrentPasswordForSelfChangeAsync(userManager, user, request, errorCollector, cancellationToken);
            if (selfError != null)
                return selfError.Value;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user).WaitAsync(cancellationToken);
        var changeResult = await userManager.ResetPasswordAsync(user, token, request.NewPassword).WaitAsync(cancellationToken);
        if (!changeResult.Succeeded)
        {
            foreach (var err in changeResult.Errors)
                errorCollector.AddError(err.Description);
            return ChangePasswordResult.ValidationFailed;
        }

        user.MustResetPassword = false;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user).WaitAsync(cancellationToken);

        await refreshTokenStore.RevokeAllForUserAsync(id, cancellationToken);

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            await notificationService.NotifyAsync(
                new NotificationEvent(
                    NotificationKind.PasswordChanged,
                    new List<NotificationRecipient> { new(null, user.Email, null) },
                    new Dictionary<string, string> { ["changedAt"] = DateTime.UtcNow.ToString("O") }),
                cancellationToken);
        }

        return ChangePasswordResult.Success;
    }

    private static async Task<ChangePasswordResult?> ValidateCurrentPasswordForSelfChangeAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        ChangePasswordRequest request,
        IValidationErrorCollector errorCollector,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            errorCollector.AddError("Current password is required when changing your own password.");
            return ChangePasswordResult.ValidationFailed;
        }
        var check = await userManager.CheckPasswordAsync(user, request.CurrentPassword!).WaitAsync(cancellationToken);
        if (!check)
        {
            errorCollector.AddError("Current password is incorrect.");
            return ChangePasswordResult.ValidationFailed;
        }
        return null;
    }
}
