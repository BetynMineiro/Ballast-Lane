using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.CrossCutting.ResultObjects;
using Ballast.Domain.Entities.Pipeline;
using Ballast.Adapters.PostgresSQL.App;

namespace Ballast.Adapters.PostgresSQL.App.Stores;

/// <summary>
/// EF Core implementation of <see cref="IPipelineExecutionStore"/> — persists artifact
/// versions, JSON artifacts and version files. The pipeline runs synchronously within the
/// request scope, so a scoped DbContext is alive for the whole run. <see cref="PersistChangesAsync"/>
/// maps to <c>SaveChangesAsync</c>; add/update/delete operations save immediately to mirror the
/// previous in-memory semantics (results are queryable right after the call).
/// </summary>
public sealed class PipelineExecutionStore(BallastAppDbContext db) : IPipelineExecutionStore
{
    public async Task<bool> ProjectExistsActiveAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineProjects
            .AnyAsync(p => p.Id == projectId && p.DeletedAtUtc == null, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ArtifactVersion?> GetVersionAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        return await db.ArtifactVersions.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == versionId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ArtifactVersion?> GetVersionForProjectAsync(Guid projectId, Guid versionId, CancellationToken cancellationToken = default)
    {
        return await db.ArtifactVersions.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == versionId && v.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ArtifactVersion?> GetVersionForUpdateAsync(Guid projectId, Guid versionId, CancellationToken cancellationToken = default)
    {
        // Tracked — the caller mutates pipeline state then calls PersistChangesAsync.
        return await db.ArtifactVersions
            .FirstOrDefaultAsync(v => v.Id == versionId && v.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> ReconcileRunningToCompletedWhenAllStepsDoneAsync(Guid projectId, Guid versionId, CancellationToken cancellationToken = default)
    {
        var v = await db.ArtifactVersions
            .FirstOrDefaultAsync(x => x.Id == versionId && x.PipelineProjectId == projectId, cancellationToken)
            .ConfigureAwait(false);
        if (v == null || v.PipelineStatus != PipelineRunStatus.Running)
            return false;

        if (v.CurrentStepIndex < MainPipelineStepIds.StepIds.Count)
            return false;

        v.PipelineStatus = PipelineRunStatus.Completed;
        v.PipelineCompletedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task PersistChangesAsync(CancellationToken cancellationToken = default)
    {
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> GetMaxVersionNumberAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.ArtifactVersions
            .Where(v => v.PipelineProjectId == projectId)
            .Select(v => (int?)v.VersionNumber)
            .MaxAsync(cancellationToken)
            .ConfigureAwait(false) ?? 0;
    }

    public async Task<ArtifactVersion> AddVersionAsync(ArtifactVersion entity, CancellationToken cancellationToken = default)
    {
        db.ArtifactVersions.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task UpdateVersionAsync(ArtifactVersion entity, CancellationToken cancellationToken = default)
    {
        db.ArtifactVersions.Update(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<CursorPage<ArtifactVersion>> ListVersionsPageAsync(Guid projectId, int pageSize, string? cursorVersionNumber, CancellationToken cancellationToken = default)
    {
        var query = db.ArtifactVersions.AsNoTracking()
            .Where(v => v.PipelineProjectId == projectId);

        if (!string.IsNullOrWhiteSpace(cursorVersionNumber) && int.TryParse(cursorVersionNumber, out var cursorNum))
            query = query.Where(v => v.VersionNumber < cursorNum);

        var window = await query
            .OrderByDescending(v => v.VersionNumber)
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var hasNext = window.Count > pageSize;
        var items = hasNext ? window.Take(pageSize).ToList() : window;
        var nextCursor = hasNext && items.Count > 0 ? items[^1].VersionNumber.ToString() : null;

        return new CursorPage<ArtifactVersion> { Items = items, HasNext = hasNext, NextCursor = nextCursor };
    }

    public async Task<IReadOnlyList<PipelineArtifact>> ListArtifactsAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineArtifacts.AsNoTracking()
            .Where(a => a.VersionId == versionId)
            .OrderBy(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineArtifact?> GetArtifactByTypeAsync(Guid versionId, string artifactType, CancellationToken cancellationToken = default)
    {
        return await db.PipelineArtifacts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.VersionId == versionId && a.ArtifactType == artifactType, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineArtifact> AddArtifactAsync(PipelineArtifact entity, CancellationToken cancellationToken = default)
    {
        db.PipelineArtifacts.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<IReadOnlyList<PipelineVersionFile>> ListFilesAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineVersionFiles.AsNoTracking()
            .Where(f => f.VersionId == versionId)
            .OrderBy(f => f.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineVersionFile?> GetFileAsync(Guid versionId, Guid fileId, CancellationToken cancellationToken = default)
    {
        return await db.PipelineVersionFiles.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == fileId && f.VersionId == versionId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PipelineVersionFile> AddFileAsync(PipelineVersionFile entity, CancellationToken cancellationToken = default)
    {
        db.PipelineVersionFiles.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<int> DeleteArtifactsAsync(Guid versionId, IReadOnlyCollection<string> artifactTypes, CancellationToken cancellationToken = default)
    {
        var toRemove = await db.PipelineArtifacts
            .Where(a => a.VersionId == versionId && artifactTypes.Contains(a.ArtifactType))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (toRemove.Count == 0)
            return 0;

        db.PipelineArtifacts.RemoveRange(toRemove);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return toRemove.Count;
    }

    public async Task<int> DeleteFilesByIdsAsync(Guid versionId, IReadOnlyCollection<Guid> fileIds, CancellationToken cancellationToken = default)
    {
        var toRemove = await db.PipelineVersionFiles
            .Where(f => f.VersionId == versionId && fileIds.Contains(f.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (toRemove.Count == 0)
            return 0;

        db.PipelineVersionFiles.RemoveRange(toRemove);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return toRemove.Count;
    }
}
