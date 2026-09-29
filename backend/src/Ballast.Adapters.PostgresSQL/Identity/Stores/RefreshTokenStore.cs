using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ballast.Application.Services.EntityId;
using Ballast.Application.Services.Jwt;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Jwt.Models;
using Ballast.CrossCutting.Security;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity.Stores;

/// <summary>
/// EF-over-InMemory refresh token store. Read-then-write consume (no raw SQL) with OAuth 2.1 refresh-token-reuse
/// detection that revokes the whole rotation family via the ParentTokenId chain + SessionId fallback.
/// </summary>
public sealed class RefreshTokenStore(
    BallastIdentityDbContext db,
    IEntityIdGenerator idGenerator,
    ILogger<RefreshTokenStore> logger) : IRefreshTokenStore
{
    public async Task SaveAsync(Guid userId, string refreshToken, DateTime expiresAtUtc, Guid sessionId, string? deviceId = null, string? deviceName = null, bool rememberMe = true, Guid? parentTokenId = null, CancellationToken cancellationToken = default)
    {
        var hash = TokenHasher.Hash(refreshToken);
        var now = DateTime.UtcNow;
        var entity = TokenEntityFactory.CreateRefreshToken(idGenerator.NewId(), userId, sessionId, hash, expiresAtUtc, now, deviceId, deviceName, rememberMe, parentTokenId);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RevokeBySessionIdAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var entity = await db.RefreshTokens
            .FirstOrDefaultAsync(r => r.UserId == userId && r.SessionId == sessionId && !r.Consumed, cancellationToken);
        if (entity == null)
            return false;
        entity.Consumed = true;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var entities = await db.RefreshTokens.Where(r => r.UserId == userId && !r.Consumed).ToListAsync(cancellationToken);
        foreach (var e in entities)
            e.Consumed = true;
        if (entities.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> HasOtherDeviceSessionAsync(Guid userId, string? deviceId, Guid excludeSessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceId)) return false;
        return await db.RefreshTokens
            .AnyAsync(r => r.UserId == userId && r.DeviceId == deviceId && r.SessionId != excludeSessionId, cancellationToken);
    }

    public async Task<RefreshTokenConsumeResult?> ConsumeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = TokenHasher.Hash(refreshToken);
        var now = DateTime.UtcNow;
        var entity = await db.RefreshTokens
            .FirstOrDefaultAsync(r => r.TokenHash == hash && !r.Consumed && r.ExpiresAtUtc > now, cancellationToken);
        if (entity != null)
        {
            entity.Consumed = true;
            await db.SaveChangesAsync(cancellationToken);
            return new RefreshTokenConsumeResult(entity.UserId, entity.RememberMe, entity.Id);
        }

        // OAuth 2.1 refresh-token-reuse detection: if the presented token was already consumed, assume the
        // chain is compromised and revoke the entire rotation family via ParentTokenId + SessionId.
        var reused = await db.RefreshTokens
            .Where(r => r.TokenHash == hash && r.Consumed)
            .Select(r => new { r.Id, r.UserId, r.SessionId })
            .FirstOrDefaultAsync(cancellationToken);
        if (reused is not null)
        {
            var userTokens = await db.RefreshTokens
                .Where(r => r.UserId == reused.UserId)
                .ToListAsync(cancellationToken);
            var byId = userTokens.ToDictionary(t => t.Id);
            var visited = new HashSet<Guid>();
            var queue = new Queue<Guid>();
            queue.Enqueue(reused.Id);
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                if (!visited.Add(id))
                    continue;
                if (!byId.TryGetValue(id, out var t))
                    continue;
                if (t.ParentTokenId.HasValue && !visited.Contains(t.ParentTokenId.Value))
                    queue.Enqueue(t.ParentTokenId.Value);
                foreach (var child in userTokens.Where(u => u.ParentTokenId == id))
                    if (!visited.Contains(child.Id))
                        queue.Enqueue(child.Id);
                foreach (var sibling in userTokens.Where(u => u.SessionId == t.SessionId))
                    if (!visited.Contains(sibling.Id))
                        queue.Enqueue(sibling.Id);
            }
            var family = userTokens.Where(t => visited.Contains(t.Id) && !t.Consumed).ToList();
            foreach (var t in family)
                t.Consumed = true;
            if (family.Count > 0)
                await db.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                "Refresh token reuse detected for user {UserId} session {SessionId} (token {TokenId}). Revoked {Revoked} active tokens in the rotation family.",
                reused.UserId, reused.SessionId, reused.Id, family.Count);
        }

        return null;
    }
}
