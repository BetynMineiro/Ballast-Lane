using Microsoft.AspNetCore.Identity;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.GetUser;

public interface IGetUserUseCase
{
    Task<UserDto?> ExecuteAsync(Guid id, CancellationToken cancellationToken = default);
}

public class GetUserUseCase(UserManager<ApplicationUser> userManager) : IGetUserUseCase
{
    public async Task<UserDto?> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (user == null)
            return null;
        var roles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken);
        return new UserDto(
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
    }
}
