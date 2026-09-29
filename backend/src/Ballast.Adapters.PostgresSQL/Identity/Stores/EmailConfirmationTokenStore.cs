using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.EntityId;
using Ballast.Application.Services.Jwt;
using Ballast.CrossCutting.Security;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity.Stores;

/// <summary>EF-over-InMemory email confirmation token store. Read-then-write consume; no raw SQL.</summary>
public sealed class EmailConfirmationTokenStore(BallastIdentityDbContext db, IEntityIdGenerator idGenerator) : IEmailConfirmationTokenStore
{
    public async Task SaveAsync(Guid userId, string code, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        var hash = TokenHasher.Hash(code);
        var entity = TokenEntityFactory.CreateEmailConfirmationToken(idGenerator.NewId(), userId, hash, expiresAtUtc, DateTime.UtcNow);
        db.EmailConfirmationTokens.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ValidateAndConsumeAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        var hash = TokenHasher.Hash(code);
        var now = DateTime.UtcNow;
        var entity = await db.EmailConfirmationTokens
            .FirstOrDefaultAsync(t => t.UserId == userId && t.TokenHash == hash && !t.Consumed && t.ExpiresAtUtc > now, cancellationToken);
        if (entity == null)
            return false;
        entity.Consumed = true;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pending = await db.EmailConfirmationTokens
            .Where(t => t.UserId == userId && !t.Consumed)
            .ToListAsync(cancellationToken);
        foreach (var t in pending)
            t.Consumed = true;
        if (pending.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
