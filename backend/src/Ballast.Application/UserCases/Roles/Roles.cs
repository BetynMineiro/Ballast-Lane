using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Roles;

/// <summary>Role item for client (e.g. dropdown). Id from AspNetRoles; Name is role name.</summary>
public record RoleItemDto(Guid Id, string Name, bool IsActive);

public interface IGetRoleUseCase
{
    Task<RoleItemDto?> ExecuteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IGetRolesListUseCase
{
    Task<CursorPage<RoleItemDto>> ExecuteAsync(PagedRequest request, CancellationToken cancellationToken = default);
}

public class GetRoleUseCase(RoleManager<ApplicationRole> roleManager) : IGetRoleUseCase
{
    public async Task<RoleItemDto?> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(id.ToString()).WaitAsync(cancellationToken);
        if (role == null) return null;
        return new RoleItemDto(role.Id, role.Name!, IsActive: true);
    }
}

/// <summary>Returns the list of roles from AspNetRoles (cursor pagination over role Id).</summary>
public class GetRolesListUseCase(RoleManager<ApplicationRole> roleManager) : IGetRolesListUseCase
{
    public async Task<CursorPage<RoleItemDto>> ExecuteAsync(PagedRequest request, CancellationToken cancellationToken = default)
    {
        var all = await roleManager.Roles
            .Select(r => new RoleItemDto(r.Id, r.Name!, true))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var cursorGuid = !string.IsNullOrWhiteSpace(request.Cursor) && Guid.TryParse(request.Cursor, out var parsed)
            ? parsed
            : (Guid?)null;

        var normalizedSearch = string.IsNullOrWhiteSpace(request.SearchText) ? null : request.SearchText.Trim();

        var filtered = all
            .Where(r => cursorGuid == null || r.Id.CompareTo(cursorGuid.Value) > 0)
            .Where(r => normalizedSearch == null || r.Name.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
            .Where(r => request.ActiveState == ActiveState.All || r.IsActive == (request.ActiveState == ActiveState.Active))
            .OrderBy(r => r.Id);

        var take = Math.Max(1, request.PageSize);
        var itemsPlusOne = filtered.Take(take + 1).ToList();
        var hasMore = itemsPlusOne.Count > take;

        var items = hasMore ? itemsPlusOne.Take(take).ToList() : itemsPlusOne;
        var nextCursor = hasMore && items.Count > 0 ? items[^1].Id.ToString() : null;

        return new CursorPage<RoleItemDto> { Items = items, NextCursor = nextCursor, HasNext = hasMore };
    }
}
