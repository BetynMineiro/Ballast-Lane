using Microsoft.AspNetCore.Identity;
using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.Lifecycle;

public enum DeleteUserResult { Success, NotFound, Forbidden }
public enum RestoreUserResult { Success, NotFound, Forbidden }
public enum SuspendUserResult { Success, NotFound, Forbidden }
public enum ResumeSuspendedUserResult { Success, NotFound, Forbidden }
public enum UnlockUserResult { Success, NotFound }

public interface IDeleteUserUseCase { Task<DeleteUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default); }
public interface IRestoreUserUseCase { Task<RestoreUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default); }
public interface ISuspendUserUseCase { Task<SuspendUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default); }
public interface IResumeSuspendedUserUseCase { Task<ResumeSuspendedUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default); }
public interface IUnlockUserUseCase { Task<UnlockUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default); }

/// <summary>Soft-deletes a user: sets DeletedAtUtc. Excluded from lists and cannot login; admin can restore.</summary>
public class DeleteUserUseCase(
    UserManager<ApplicationUser> userManager,
    IValidationErrorCollector errorCollector,
    ICurrentUserContext currentUser) : IDeleteUserUseCase
{
    public async Task<DeleteUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId == id)
        {
            errorCollector.AddError("You cannot delete your own account.");
            return DeleteUserResult.Forbidden;
        }

        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return DeleteUserResult.NotFound;

        user.DeletedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        return DeleteUserResult.Success;
    }
}

/// <summary>Restores a soft-deleted user: clears DeletedAtUtc. Admin only.</summary>
public class RestoreUserUseCase(
    UserManager<ApplicationUser> userManager,
    ICurrentUserContext currentUser) : IRestoreUserUseCase
{
    public async Task<RestoreUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAdmin)
            return RestoreUserResult.Forbidden;

        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc == null)
            return RestoreUserResult.NotFound;

        user.DeletedAtUtc = null;
        await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        return RestoreUserResult.Success;
    }
}

/// <summary>Admin suspends an account: blocks sign-in until resume. Revokes all refresh tokens.</summary>
public class SuspendUserUseCase(
    UserManager<ApplicationUser> userManager,
    ICurrentUserContext currentUser,
    IRefreshTokenStore refreshTokenStore,
    INotificationService notificationService) : ISuspendUserUseCase
{
    public async Task<SuspendUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAdmin)
            return SuspendUserResult.Forbidden;

        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return SuspendUserResult.NotFound;

        user.AdminSuspendedAtUtc = DateTime.UtcNow;
        user.UpdatedAtUtc = DateTime.UtcNow;
        var update = await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        if (!update.Succeeded)
            return SuspendUserResult.NotFound;

        await refreshTokenStore.RevokeAllForUserAsync(id, cancellationToken);

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            await notificationService.NotifyAsync(
                new NotificationEvent(
                    NotificationKind.AccountSuspended,
                    new List<NotificationRecipient> { new(null, user.Email, null) },
                    new Dictionary<string, string> { ["suspendedAt"] = DateTime.UtcNow.ToString("O") }),
                cancellationToken);
        }

        return SuspendUserResult.Success;
    }
}

/// <summary>Clears admin suspension only (not soft-delete restore). Admin only.</summary>
public class ResumeSuspendedUserUseCase(
    UserManager<ApplicationUser> userManager,
    ICurrentUserContext currentUser) : IResumeSuspendedUserUseCase
{
    public async Task<ResumeSuspendedUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAdmin)
            return ResumeSuspendedUserResult.Forbidden;

        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null || user.AdminSuspendedAtUtc == null)
            return ResumeSuspendedUserResult.NotFound;

        user.AdminSuspendedAtUtc = null;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        return ResumeSuspendedUserResult.Success;
    }
}

/// <summary>Unlocks a user account (clears lockout). Admin only. Idempotent.</summary>
public class UnlockUserUseCase(UserManager<ApplicationUser> userManager) : IUnlockUserUseCase
{
    public async Task<UnlockUserResult> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return UnlockUserResult.NotFound;

        await userManager.SetLockoutEndDateAsync(user, null).WaitAsync(cancellationToken);
        await userManager.ResetAccessFailedCountAsync(user).WaitAsync(cancellationToken);
        return UnlockUserResult.Success;
    }
}
