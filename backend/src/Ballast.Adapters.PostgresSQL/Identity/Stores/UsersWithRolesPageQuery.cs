using Microsoft.EntityFrameworkCore;
using Ballast.Application.UserCases.Users.ListUsers;
using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;
using Ballast.Domain.Entities.Identity;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity.Stores;

/// <summary>Loads a page of users with their roles in at most two queries (no N+1). Cursor is the last User.Id.</summary>
public class UsersWithRolesPageQuery(BallastIdentityDbContext db) : IUsersWithRolesPageQuery
{
    public async Task<CursorPage<(ApplicationUser User, IReadOnlyList<string> Roles)>> GetPageAsync(
        int pageSize,
        string? cursor,
        string? searchText,
        ActiveState activeState,
        CancellationToken cancellationToken = default,
        string? roleFilter = null)
    {
        Guid? cursorGuid = null;
        if (!string.IsNullOrWhiteSpace(cursor) && Guid.TryParse(cursor, out var parsed))
            cursorGuid = parsed;

        var normalizedSearch = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim().ToLowerInvariant();

        HashSet<Guid>? roleFilteredIds = null;
        if (!string.IsNullOrWhiteSpace(roleFilter))
        {
            var ids = await db.UserRoles
                .AsNoTracking()
                .Join(db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .Where(x => x.Name == roleFilter)
                .Select(x => x.UserId)
                .ToListAsync(cancellationToken);
            roleFilteredIds = [.. ids];
        }

        IQueryable<ApplicationUser> query = db.Users.AsNoTracking()
            .Where(u => cursorGuid == null || u.Id > cursorGuid.Value)
            .Where(u => normalizedSearch == null
                         || (u.Email != null && u.Email.ToLower().Contains(normalizedSearch))
                         || (u.UserName != null && u.UserName.ToLower().Contains(normalizedSearch)));

        if (roleFilteredIds != null)
            query = query.Where(u => roleFilteredIds.Contains(u.Id));

        if (activeState == ActiveState.Active)
            query = query.Where(u => u.DeletedAtUtc == null);
        else if (activeState == ActiveState.Inactive)
            query = query.Where(u => u.DeletedAtUtc != null);

        query = query.OrderBy(u => u.Id);

        var users = await query.Take(pageSize + 1).ToListAsync(cancellationToken);

        var hasMore = users.Count > pageSize;
        if (hasMore)
            users = users.Take(pageSize).ToList();

        if (users.Count == 0)
            return new CursorPage<(ApplicationUser, IReadOnlyList<string>)> { Items = [], NextCursor = null, HasNext = false };

        var userIds = users.Select(u => u.Id).ToList();
        var rolePairs = await db.UserRoles
            .AsNoTracking()
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .ToListAsync(cancellationToken);

        var rolesByUser = rolePairs
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Name!).ToList());

        var items = users.Select(u => (u, rolesByUser.GetValueOrDefault(u.Id) ?? (IReadOnlyList<string>)[])).ToList();
        var nextCursor = hasMore ? users[^1].Id.ToString() : null;

        return new CursorPage<(ApplicationUser User, IReadOnlyList<string> Roles)>
        {
            Items = items,
            NextCursor = nextCursor,
            HasNext = hasMore
        };
    }
}
