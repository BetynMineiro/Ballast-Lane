using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.Auth;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity.Stores;

/// <summary>
/// Returns false when the user is soft-deleted or admin-suspended, so a stolen / pre-revocation JWT stops
/// working on the next request instead of surviving for the full token TTL.
/// </summary>
public sealed class UserRevocationCheck(BallastIdentityDbContext db) : IUserRevocationCheck
{
    public async Task<bool> IsValidAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var status = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.DeletedAtUtc, u.AdminSuspendedAtUtc })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return status is { DeletedAtUtc: null, AdminSuspendedAtUtc: null };
    }
}

/// <summary>Reads <c>MustResetPassword</c> for the user behind the request. Fails open (false) on any miss.</summary>
public sealed class PasswordResetStatusChecker(BallastIdentityDbContext db) : IPasswordResetStatusChecker
{
    public async Task<bool> RequiresResetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => (bool?)u.MustResetPassword)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false) ?? false;
    }
}
