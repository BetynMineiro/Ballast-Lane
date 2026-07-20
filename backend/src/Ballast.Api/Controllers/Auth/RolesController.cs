using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Ballast.Application.UserCases.Roles;
using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;

namespace Ballast.Api.Controllers.Auth;

/// <summary>Roles read-only API. List is available to any authenticated user; Get by id is Admin only.</summary>
[ApiController]
[Route("v1/ballast/roles")]
[Produces("application/json")]
[Authorize]
[EnableRateLimiting("api")]
public class RolesController(
    IGetRolesListUseCase getRolesListUseCase,
    IGetRoleUseCase getRoleUseCase) : ControllerBase
{
    /// <summary>List all roles. Available to any authenticated user.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(Result<CursorPage<RoleItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<CursorPage<RoleItemDto>>>> List(
        [FromQuery] int? pageSize,
        [FromQuery] string? cursor,
        [FromQuery] string? searchText,
        [FromQuery] ActiveState activeState = ActiveState.All,
        CancellationToken cancellationToken = default)
    {
        var size = pageSize is >= 1 and <= 500 ? pageSize.Value : 10;
        if (!string.IsNullOrWhiteSpace(cursor) && !Guid.TryParse(cursor, out _))
            return Ok(Result<CursorPage<RoleItemDto>>.Fail(["Cursor must be a valid GUID."]));

        var request = new PagedRequest
        {
            PageSize = size,
            Cursor = string.IsNullOrWhiteSpace(cursor) ? null : cursor.Trim(),
            SearchText = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim(),
            ActiveState = activeState
        };

        var page = await getRolesListUseCase.ExecuteAsync(request, cancellationToken);
        return Ok(Result<CursorPage<RoleItemDto>>.Ok(page));
    }

    /// <summary>Get one role by id. Admin only.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Result<RoleItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<RoleItemDto>>> Get(Guid id, CancellationToken cancellationToken)
    {
        var role = await getRoleUseCase.ExecuteAsync(id, cancellationToken);
        if (role == null)
            return NotFound();
        return Ok(Result<RoleItemDto>.Ok(role));
    }
}
