using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Domain.Entities.Pipeline;
using Ballast.Adapters.PostgresSQL.App;

namespace Ballast.Adapters.PostgresSQL.App.Stores;

/// <summary>EF Core implementation of <see cref="IPipelineFinalArtifactStore"/>.</summary>
public sealed class PipelineFinalArtifactStore(BallastAppDbContext db) : IPipelineFinalArtifactStore
{
    public async Task<IReadOnlyList<PipelineFinalArtifact>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineFinalArtifacts.AsNoTracking()
            .Where(a => a.PipelineProjectId == projectId)
            .OrderBy(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineFinalArtifact?> GetByIdAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineFinalArtifacts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == documentId && a.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineFinalArtifact> AddAsync(PipelineFinalArtifact entity, CancellationToken cancellationToken = default)
    {
        db.PipelineFinalArtifacts.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<bool> DeleteAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        var artifact = await db.PipelineFinalArtifacts
            .FirstOrDefaultAsync(a => a.Id == documentId && a.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
        if (artifact == null)
            return false;

        db.PipelineFinalArtifacts.Remove(artifact);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
