using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.EntityId;
using Ballast.Application.Services.Jwt;
using Ballast.CrossCutting.Security;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity.Stores;

/// <summary>EF-over-InMemory password reset code store. Read-then-write consume; no raw SQL.</summary>
public sealed class PasswordResetCodeStore(BallastIdentityDbContext db, IEntityIdGenerator idGenerator) : IPasswordResetCodeStore
{
    public async Task SaveAsync(Guid userId, string code, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        var hash = TokenHasher.Hash(code);
        var entity = TokenEntityFactory.CreatePasswordResetCode(idGenerator.NewId(), userId, hash, expiresAtUtc, DateTime.UtcNow);
        db.PasswordResetCodes.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid?> ValidateAndConsumeAsync(string email, string code, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user == null)
            return null;

        var hash = TokenHasher.Hash(code);
        var now = DateTime.UtcNow;
        var entity = await db.PasswordResetCodes
            .FirstOrDefaultAsync(r => r.UserId == user.Id && r.CodeHash == hash && !r.Consumed && r.ExpiresAtUtc > now, cancellationToken);
        if (entity == null)
            return null;
        entity.Consumed = true;
        await db.SaveChangesAsync(cancellationToken);
        return entity.UserId;
    }

    public async Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pending = await db.PasswordResetCodes
            .Where(r => r.UserId == userId && !r.Consumed)
            .ToListAsync(cancellationToken);
        foreach (var r in pending)
            r.Consumed = true;
        if (pending.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
