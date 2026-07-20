using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Ballast.Application.UserCases.Users;
using Ballast.Application.UserCases.Users.AdminSendPasswordReset;
using Ballast.Application.UserCases.Users.ChangePassword;
using Ballast.Application.UserCases.Users.CreateUser;
using Ballast.Application.UserCases.Users.GetUser;
using Ballast.Application.UserCases.Users.Lifecycle;
using Ballast.Application.UserCases.Users.ListUsers;
using Ballast.Application.UserCases.Users.UpdateUser;
using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;
using Ballast.CrossCutting.Validation;

namespace Ballast.Api.Controllers.Auth;

/// <summary>User management: list, get, create, update, change password, suspend/resume/unlock/delete/restore.</summary>
[ApiController]
[Route("v1/ballast/users")]
[Produces("application/json")]
[Authorize]
[EnableRateLimiting("api")]
public class UsersController(
    IListUsersUseCase listUsersUseCase,
    IGetUserUseCase getUserUseCase,
    ICreateUserUseCase createUserUseCase,
    IUpdateUserUseCase updateUserUseCase,
    IChangePasswordUseCase changePasswordUseCase,
    IDeleteUserUseCase deleteUserUseCase,
    IRestoreUserUseCase restoreUserUseCase,
    IUnlockUserUseCase unlockUserUseCase,
    ISuspendUserUseCase suspendUserUseCase,
    IResumeSuspendedUserUseCase resumeSuspendedUserUseCase,
    IAdminSendPasswordResetUseCase adminSendPasswordResetUseCase,
    IValidationErrorCollector errorCollector) : ControllerBase
{
    /// <summary>List users (paginated). Admin only.</summary>
    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Result<CursorPage<UserDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<CursorPage<UserDto>>>> List([FromQuery] PagedRequest request, CancellationToken cancellationToken)
    {
        var pageSize = request.PageSize is >= 1 and <= 500 ? request.PageSize : 10;
        var cursor = request.Cursor;
        if (!string.IsNullOrWhiteSpace(cursor) && !Guid.TryParse(cursor, out _))
            return Ok(Result<CursorPage<UserDto>>.Fail(["Cursor must be a valid GUID."]));

        var paged = new PagedRequest
        {
            PageSize = pageSize,
            Cursor = string.IsNullOrWhiteSpace(cursor) ? null : cursor.Trim(),
            SearchText = string.IsNullOrWhiteSpace(request.SearchText) ? null : request.SearchText!.Trim(),
            ActiveState = request.ActiveState,
            Role = string.IsNullOrWhiteSpace(request.Role) ? null : request.Role!.Trim()
        };
        var page = await listUsersUseCase.ExecuteAsync(paged, cancellationToken);
        return Ok(Result<CursorPage<UserDto>>.Ok(page));
    }

    /// <summary>Get current user profile.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<UserDto>>> MeGet(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var id))
            return NotFound();

        var user = await getUserUseCase.ExecuteAsync(id, cancellationToken);
        if (user == null)
            return NotFound();
        return Ok(Result<UserDto>.Ok(user));
    }

    /// <summary>Update current user profile (userName, phoneNumber only).</summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<UserDto>>> MePut([FromBody] UpdateMeRequest? body, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var id))
            return NotFound();

        var request = new UpdateUserRequest
        {
            UserName = body?.UserName,
            PhoneNumber = body?.PhoneNumber,
            Roles = null
        };
        var (result, user) = await updateUserUseCase.ExecuteAsync(id, request, cancellationToken);
        return result switch
        {
            UpdateUserResult.NotFound => NotFound(),
            UpdateUserResult.ValidationFailed => BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode)),
            UpdateUserResult.Forbidden => Forbid(),
            _ => Ok(Result<UserDto>.Ok(user!))
        };
    }

    /// <summary>Get one user by id. Admin only.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<UserDto>>> Get(Guid id, CancellationToken cancellationToken)
    {
        var user = await getUserUseCase.ExecuteAsync(id, cancellationToken);
        if (user == null)
            return NotFound();
        return Ok(Result<UserDto>.Ok(user));
    }

    /// <summary>Create a user. Admin only. Created with EmailConfirmed = true.</summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<UserDto>>> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await createUserUseCase.ExecuteAsync(request, cancellationToken);
        if (user == null)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return CreatedAtAction(nameof(Get), new { id = user.Id }, Result<UserDto>.Ok(user));
    }

    /// <summary>Update user. Self or Admin (enforced in use case). Role changes are Admin only.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<UserDto>>> Update(Guid id, [FromBody] UpdateUserRequest? request, CancellationToken cancellationToken)
    {
        var (result, user) = await updateUserUseCase.ExecuteAsync(id, request ?? new UpdateUserRequest(), cancellationToken);
        return result switch
        {
            UpdateUserResult.Forbidden => Forbid(),
            UpdateUserResult.NotFound => NotFound(),
            UpdateUserResult.ValidationFailed => BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode)),
            _ => Ok(Result<UserDto>.Ok(user!))
        };
    }

    /// <summary>Admin suspends the account (blocks sign-in until resume). Revokes all refresh tokens.</summary>
    [HttpPatch("{id:guid}/suspend")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Suspend(Guid id, CancellationToken cancellationToken)
    {
        var result = await suspendUserUseCase.ExecuteAsync(id, cancellationToken);
        return result switch
        {
            SuspendUserResult.Forbidden => Forbid(),
            SuspendUserResult.NotFound => NotFound(),
            _ => NoContent()
        };
    }

    /// <summary>Clears admin suspension only. Admin only.</summary>
    [HttpPatch("{id:guid}/resume-suspension")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ResumeSuspension(Guid id, CancellationToken cancellationToken)
    {
        var result = await resumeSuspendedUserUseCase.ExecuteAsync(id, cancellationToken);
        return result switch
        {
            ResumeSuspendedUserResult.Forbidden => Forbid(),
            ResumeSuspendedUserResult.NotFound => NotFound(),
            _ => NoContent()
        };
    }

    /// <summary>Admin: send a password reset code to the user's email.</summary>
    [HttpPost("{id:guid}/send-password-reset")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> SendPasswordReset(Guid id, CancellationToken cancellationToken)
    {
        var ok = await adminSendPasswordResetUseCase.ExecuteAsync(id, cancellationToken);
        if (!ok)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return NoContent();
    }

    /// <summary>Unlock a locked user account. Admin only. Idempotent.</summary>
    [HttpPatch("{id:guid}/unlock")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Unlock(Guid id, CancellationToken cancellationToken)
    {
        var result = await unlockUserUseCase.ExecuteAsync(id, cancellationToken);
        return result == UnlockUserResult.NotFound ? NotFound() : NoContent();
    }

    /// <summary>Change password. Admin or self. Self: CurrentPassword + NewPassword; Admin: only NewPassword.</summary>
    [HttpPatch("{id:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await changePasswordUseCase.ExecuteAsync(id, request, cancellationToken);
        switch (result)
        {
            case ChangePasswordResult.Forbidden:
                return Forbid();
            case ChangePasswordResult.NotFound:
                return NotFound();
        }

        if (result != ChangePasswordResult.Success)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode));
        return NoContent();
    }

    /// <summary>Delete a user (soft delete). Admin only. Cannot delete yourself.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await deleteUserUseCase.ExecuteAsync(id, cancellationToken);
        return result switch
        {
            DeleteUserResult.NotFound => NotFound(),
            DeleteUserResult.Forbidden => BadRequest(Result<object>.Fail(errorCollector.GetErrors(), code: errorCollector.FirstCode)),
            _ => NoContent()
        };
    }

    /// <summary>Restore a soft-deleted user. Admin only.</summary>
    [HttpPatch("{id:guid}/restore")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        var result = await restoreUserUseCase.ExecuteAsync(id, cancellationToken);
        return result switch
        {
            RestoreUserResult.NotFound => NotFound(),
            RestoreUserResult.Forbidden => Forbid(),
            _ => NoContent()
        };
    }

    private bool TryGetCurrentUserId(out Guid id)
    {
        var idClaim = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(idClaim, out id);
    }
}
