using Microsoft.AspNetCore.Identity;
using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.UpdateUser;

public enum UpdateUserResult { Success, NotFound, Forbidden, ValidationFailed }

public interface IUpdateUserUseCase
{
    Task<(UpdateUserResult Result, UserDto? User)> ExecuteAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);
}

public class UpdateUserUseCase(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IValidator<UpdateUserRequest> validator,
    IValidationErrorCollector errorCollector,
    ICurrentUserContext currentUser,
    IRefreshTokenStore refreshTokenStore,
    INotificationService notificationService) : IUpdateUserUseCase
{
    public async Task<(UpdateUserResult Result, UserDto? User)> ExecuteAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId != id && !currentUser.IsAdmin)
            return (UpdateUserResult.Forbidden, null);

        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return (UpdateUserResult.ValidationFailed, null);
        }

        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return (UpdateUserResult.NotFound, null);

        var oldPhone = user.PhoneNumber;
        var updated = ApplyUserNameAndPhone(user, request);
        var phoneChanged = !string.Equals(oldPhone, user.PhoneNumber, StringComparison.Ordinal);
        var roleResult = await ApplyRoleChangeAsync(user, request.Roles, cancellationToken).ConfigureAwait(false);
        if (roleResult == false)
            return (UpdateUserResult.ValidationFailed, null);
        if (roleResult == true)
            updated = true;

        var mustResetFlipped = false;
        if (request.MustResetPassword.HasValue && currentUser.IsAdmin && user.MustResetPassword != request.MustResetPassword.Value)
        {
            mustResetFlipped = request.MustResetPassword.Value && !user.MustResetPassword;
            user.MustResetPassword = request.MustResetPassword.Value;
            updated = true;
        }

        if (updated)
        {
            user.UpdatedAtUtc = DateTime.UtcNow;
            if (!await TrySaveUserAsync(user, cancellationToken))
                return (UpdateUserResult.ValidationFailed, null);
        }

        if (mustResetFlipped)
            await refreshTokenStore.RevokeAllForUserAsync(user.Id, cancellationToken).ConfigureAwait(false);

        if (phoneChanged && !string.IsNullOrWhiteSpace(user.Email))
        {
            await notificationService.NotifyAsync(
                new NotificationEvent(
                    NotificationKind.PhoneChanged,
                    new List<NotificationRecipient> { new(null, user.Email, null) },
                    new Dictionary<string, string> { ["changedAt"] = DateTime.UtcNow.ToString("O") }),
                cancellationToken).ConfigureAwait(false);
        }

        var roles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken);
        var dto = new UserDto(
            user.Id,
            user.Email ?? string.Empty,
            user.UserName,
            user.PhoneNumber,
            user.PhoneNumberConfirmed,
            roles.AsReadOnly(),
            user.DeletedAtUtc == null,
            ApplicationUserLockout.IsLockedOut(user),
            user.AdminSuspendedAtUtc != null,
            user.MustResetPassword,
            user.CreatedAtUtc,
            user.UpdatedAtUtc);
        return (UpdateUserResult.Success, dto);
    }

    private async Task<bool> TrySaveUserAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var updateResult = await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
                errorCollector.AddError(error.Description);
            return false;
        }
        return true;
    }

    private static bool ApplyUserNameAndPhone(ApplicationUser user, UpdateUserRequest request)
    {
        var updated = false;
        if (!string.IsNullOrWhiteSpace(request.UserName))
        {
            user.UserName = request.UserName.Trim();
            updated = true;
        }
        if (request.PhoneNumber != null)
        {
            var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
            updated = true;
        }
        return updated;
    }

    /// <returns>true if roles were updated, false if validation failed, null if no role change.</returns>
    private async Task<bool?> ApplyRoleChangeAsync(ApplicationUser user, IReadOnlyList<string>? newRoles, CancellationToken cancellationToken)
    {
        if (newRoles == null || !currentUser.IsAdmin)
            return null;

        foreach (var roleName in newRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName).WaitAsync(cancellationToken).ConfigureAwait(false))
            {
                errorCollector.AddError($"The role '{roleName}' does not exist.");
                return false;
            }
        }

        var currentRoles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken).ConfigureAwait(false);
        if (currentRoles.Count > 0)
            await userManager.RemoveFromRolesAsync(user, currentRoles).WaitAsync(cancellationToken).ConfigureAwait(false);
        foreach (var roleName in newRoles)
            await userManager.AddToRoleAsync(user, roleName).WaitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
