using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.ListUsers;

public interface IListUsersUseCase
{
    Task<CursorPage<UserDto>> ExecuteAsync(PagedRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Loads a page of users with all their roles in at most two queries (no N+1). Implemented in the Identity adapter.</summary>
public interface IUsersWithRolesPageQuery
{
    Task<CursorPage<(ApplicationUser User, IReadOnlyList<string> Roles)>> GetPageAsync(
        int pageSize,
        string? cursor,
        string? searchText,
        ActiveState activeState,
        CancellationToken cancellationToken = default,
        string? roleFilter = null);
}

public class ListUsersUseCase(IUsersWithRolesPageQuery usersWithRolesPageQuery) : IListUsersUseCase
{
    public async Task<CursorPage<UserDto>> ExecuteAsync(PagedRequest request, CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, 500);
        var page = await usersWithRolesPageQuery.GetPageAsync(pageSize, request.Cursor, request.SearchText, request.ActiveState, cancellationToken, request.Role);

        var items = page.Items.Select(t => MapToDto(t.User, t.Roles)).ToList();

        return new CursorPage<UserDto>
        {
            Items = items,
            NextCursor = page.NextCursor,
            HasNext = page.HasNext
        };
    }

    private static UserDto MapToDto(ApplicationUser u, IReadOnlyList<string> roles) => new(
        u.Id,
        u.Email ?? string.Empty,
        u.UserName,
        u.PhoneNumber,
        u.PhoneNumberConfirmed,
        roles,
        u.DeletedAtUtc == null,
        ApplicationUserLockout.IsLockedOut(u),
        u.AdminSuspendedAtUtc != null,
        u.MustResetPassword,
        u.CreatedAtUtc,
        u.UpdatedAtUtc);
}
