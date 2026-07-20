using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ballast.Application.Services.EntityId;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.CreateUser;

/// <summary>Resolves the role name assigned to new users when none is specified (IsDefaultForNewUsers in DB).</summary>
public interface IDefaultRoleNameProvider
{
    Task<string?> GetDefaultRoleNameAsync(CancellationToken cancellationToken = default);
}

public class DefaultRoleNameProvider(RoleManager<ApplicationRole> roleManager) : IDefaultRoleNameProvider
{
    public async Task<string?> GetDefaultRoleNameAsync(CancellationToken cancellationToken = default)
    {
        var role = await roleManager.Roles
            .FirstOrDefaultAsync(r => r.IsDefaultForNewUsers, cancellationToken)
            .ConfigureAwait(false);
        return role?.Name;
    }
}

public interface ICreateUserUseCase
{
    Task<UserDto?> ExecuteAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
}

public class CreateUserUseCase(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IDefaultRoleNameProvider defaultRoleNameProvider,
    IEntityIdGenerator idGenerator,
    IValidator<CreateUserRequest> validator,
    IValidationErrorCollector errorCollector) : ICreateUserUseCase
{
    public async Task<UserDto?> ExecuteAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (!TryValidateRequest(request))
            return null;
        var roleNames = request.Roles?.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).ToList() ?? [];
        if (!await EnsureRolesExistAsync(roleNames, cancellationToken))
            return null;
        var existing = await userManager.FindByEmailAsync(request.Email).WaitAsync(cancellationToken);
        if (!EnsureEmailNotInUse(existing))
            return null;

        var userName = request.UserName.Trim();
        if (!await EnsureUserNameNotInUseAsync(userName, cancellationToken))
            return null;

        var user = BuildNewUser(request, userName);
        if (!await TryCreateUserAsync(user, request.Password, cancellationToken))
            return null;
        await AssignRolesAsync(user, roleNames, cancellationToken);

        var roles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken);
        return MapToDto(user, roles);
    }

    private bool TryValidateRequest(CreateUserRequest request)
    {
        var validation = validator.Validate(request);
        if (validation.IsValid)
            return true;
        foreach (var error in validation.Errors)
            errorCollector.AddError(error);
        return false;
    }

    private async Task<bool> EnsureRolesExistAsync(IReadOnlyList<string> roleNames, CancellationToken cancellationToken)
    {
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName).WaitAsync(cancellationToken))
            {
                errorCollector.AddError($"The role '{roleName}' does not exist.");
                return false;
            }
        }
        return true;
    }

    private bool EnsureEmailNotInUse(ApplicationUser? existing)
    {
        if (existing == null)
            return true;
        errorCollector.AddError(existing.DeletedAtUtc != null
            ? "An account with this email was deactivated. Contact admin to restore."
            : "A user with this email already exists.");
        return false;
    }

    private async Task<bool> EnsureUserNameNotInUseAsync(string userName, CancellationToken cancellationToken)
    {
        var existing = await userManager.FindByNameAsync(userName).WaitAsync(cancellationToken);
        if (existing == null)
            return true;
        errorCollector.AddError(existing.DeletedAtUtc != null
            ? "An account with this user name was deactivated. Contact admin to restore."
            : "A user with this user name already exists.");
        return false;
    }

    private ApplicationUser BuildNewUser(CreateUserRequest request, string userName)
    {
        var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        return new ApplicationUser
        {
            Id = idGenerator.NewId(),
            UserName = userName,
            Email = request.Email,
            EmailConfirmed = true,
            PhoneNumber = phone,
            PhoneNumberConfirmed = false,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private async Task<bool> TryCreateUserAsync(ApplicationUser user, string password, CancellationToken cancellationToken)
    {
        var result = await userManager.CreateAsync(user, password).WaitAsync(cancellationToken);
        if (result.Succeeded)
            return true;
        foreach (var err in result.Errors)
            errorCollector.AddError(err.Description);
        return false;
    }

    private async Task AssignRolesAsync(ApplicationUser user, IReadOnlyList<string> roleNames, CancellationToken cancellationToken)
    {
        if (roleNames.Count > 0)
        {
            foreach (var roleName in roleNames)
                await userManager.AddToRoleAsync(user, roleName).WaitAsync(cancellationToken);
            return;
        }
        var defaultName = await defaultRoleNameProvider.GetDefaultRoleNameAsync(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(defaultName))
            await userManager.AddToRoleAsync(user, defaultName).WaitAsync(cancellationToken);
    }

    private static UserDto MapToDto(ApplicationUser user, IList<string> roles) => new(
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
