using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Domain.Entities.Pipeline;
using Ballast.Adapters.PostgresSQL.App;

namespace Ballast.Adapters.PostgresSQL.App.Stores;

/// <summary>EF Core implementation of <see cref="IPipelineHtmlPocStore"/>.</summary>
public sealed class PipelineHtmlPocStore(BallastAppDbContext db) : IPipelineHtmlPocStore
{
    public async Task<IReadOnlyList<PipelineHtmlPoc>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineHtmlPocs.AsNoTracking()
            .Where(p => p.PipelineProjectId == projectId)
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineHtmlPoc?> GetByIdAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineHtmlPocs.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == documentId && p.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineHtmlPoc?> FindTrackedByProjectAndKindAsync(Guid projectId, HtmlPocKind kind, CancellationToken cancellationToken = default)
    {
        // Tracked — the caller may mutate the returned entity then call SaveTrackedAsync.
        return await db.PipelineHtmlPocs
            .FirstOrDefaultAsync(p => p.PipelineProjectId == projectId && p.PocKind == kind, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineHtmlPoc> AddAsync(PipelineHtmlPoc entity, CancellationToken cancellationToken = default)
    {
        db.PipelineHtmlPocs.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task SaveTrackedAsync(CancellationToken cancellationToken = default)
    {
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> DeleteAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        var poc = await db.PipelineHtmlPocs
            .FirstOrDefaultAsync(p => p.Id == documentId && p.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
        if (poc == null)
            return false;

        db.PipelineHtmlPocs.Remove(poc);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
