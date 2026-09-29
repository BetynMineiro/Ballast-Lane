using Microsoft.EntityFrameworkCore;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.CrossCutting.RequestObjects;
using Ballast.Domain.Entities.Pipeline;
using Ballast.Adapters.PostgresSQL.App;

namespace Ballast.Adapters.PostgresSQL.App.Stores;

/// <summary>
/// EF Core implementation of <see cref="IPipelineProjectStore"/>. Persists projects to the
/// relational store (PostgreSQL in normal operation, EF InMemory in E2E). The "latest pipeline
/// status per project" is computed from the persisted <see cref="Domain.Entities.Pipeline.ArtifactVersion"/>
/// rows (highest version number per project).
/// </summary>
public sealed class PipelineProjectStore(BallastAppDbContext db) : IPipelineProjectStore
{
    public async Task<PipelineProject?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await db.PipelineProjects
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PipelineProject>> GetAllAsync(
        string? searchText,
        ActiveState activeState,
        CancellationToken cancellationToken = default)
    {
        var query = db.PipelineProjects.AsNoTracking();

        query = activeState switch
        {
            ActiveState.Active => query.Where(p => p.DeletedAtUtc == null),
            ActiveState.Inactive => query.Where(p => p.DeletedAtUtc != null),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim().ToLower();
            // Case-insensitive contains — provider-agnostic (LOWER on Npgsql, works on InMemory).
            query = query.Where(p => p.Name.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyDictionary<Guid, (Guid VersionId, PipelineRunStatus PipelineStatus)>> GetLatestArtifactVersionPipelineByProjectIdsAsync(
        IReadOnlyList<Guid> projectIds,
        CancellationToken cancellationToken = default)
    {
        if (projectIds.Count == 0)
            return new Dictionary<Guid, (Guid, PipelineRunStatus)>();

        // Highest version number per project → its pipeline status. Version counts per project
        // are small, so grouping the listed projects' versions client-side is provider-agnostic.
        var versions = await db.ArtifactVersions.AsNoTracking()
            .Where(v => projectIds.Contains(v.PipelineProjectId))
            .Select(v => new { v.PipelineProjectId, v.Id, v.VersionNumber, v.PipelineStatus })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return versions
            .GroupBy(v => v.PipelineProjectId)
            .Select(g => g.OrderByDescending(v => v.VersionNumber).First())
            .ToDictionary(v => v.PipelineProjectId, v => (v.Id, v.PipelineStatus));
    }

    public async Task<PipelineProject> CreateAsync(PipelineProject entity, CancellationToken cancellationToken = default)
    {
        db.PipelineProjects.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<PipelineProject?> UpdateAsync(Guid id, string name, string? description, DateOnly? expectedDate, bool isActive, Guid updatedByUserId, CancellationToken cancellationToken = default)
    {
        var project = await db.PipelineProjects
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (project == null)
            return null;

        project.Name = name;
        project.Description = description;
        project.ExpectedDate = expectedDate;
        if (!isActive && project.DeletedAtUtc == null)
            project.DeletedAtUtc = DateTime.UtcNow;
        else if (isActive)
            project.DeletedAtUtc = null;
        project.SetUpdatedBy(updatedByUserId);

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return project;
    }

    public async Task<PipelineProject?> RestoreAsync(Guid id, Guid restoredByUserId, CancellationToken cancellationToken = default)
    {
        var project = await db.PipelineProjects
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (project == null || project.DeletedAtUtc == null)
            return null;

        project.DeletedAtUtc = null;
        project.SetUpdatedBy(restoredByUserId);

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return project;
    }

    public async Task<bool> SoftDeleteAsync(Guid id, Guid deletedByUserId, CancellationToken cancellationToken = default)
    {
        var project = await db.PipelineProjects
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (project == null)
            return false;

        project.DeletedAtUtc = DateTime.UtcNow;
        project.SetUpdatedBy(deletedByUserId);

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
