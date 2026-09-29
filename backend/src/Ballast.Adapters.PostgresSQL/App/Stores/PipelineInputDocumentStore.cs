using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Domain.Entities.Pipeline;
using Ballast.Adapters.PostgresSQL.App;

namespace Ballast.Adapters.PostgresSQL.App.Stores;

/// <summary>EF Core implementation of <see cref="IPipelineInputDocumentStore"/>.</summary>
public sealed class PipelineInputDocumentStore(BallastAppDbContext db) : IPipelineInputDocumentStore
{
    public async Task<IReadOnlyList<PipelineInputDocument>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineInputDocuments.AsNoTracking()
            .Where(d => d.PipelineProjectId == projectId)
            .OrderBy(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineInputDocument?> GetByIdAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineInputDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineInputDocument> AddAsync(PipelineInputDocument entity, CancellationToken cancellationToken = default)
    {
        db.PipelineInputDocuments.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<bool> DeleteAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        var doc = await db.PipelineInputDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
        if (doc == null)
            return false;

        db.PipelineInputDocuments.Remove(doc);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
