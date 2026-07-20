using Ballast.Application.Interfaces.Pipeline;
using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;

namespace Ballast.Application.UserCases.Pipeline.Projects;

public class ListPipelineProjectsUseCase(IPipelineProjectStore store) : IListPipelineProjectsUseCase
{
    public async Task<CursorPage<PipelineProjectItemDto>> ExecuteAsync(
        string? searchText,
        ActiveState activeState,
        string? cursor,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(pageSize, 1, 500);

        // Store returns the full filtered set ordered newest-first (by CreatedAtUtc desc).
        var all = await store.GetAllAsync(searchText, activeState, cancellationToken).ConfigureAwait(false);

        IEnumerable<Domain.Entities.Pipeline.PipelineProject> sequence = all;
        if (!string.IsNullOrWhiteSpace(cursor) && Guid.TryParse(cursor, out var cursorId))
        {
            var index = -1;
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i].Id == cursorId)
                {
                    index = i;
                    break;
                }
            }

            // Unknown cursor -> return an empty tail (client stops paging).
            sequence = index >= 0 ? all.Skip(index + 1) : [];
        }

        // Take one extra to detect whether another page exists.
        var window = sequence.Take(limit + 1).ToList();
        var hasNext = window.Count > limit;
        var pageProjects = hasNext ? window.Take(limit).ToList() : window;

        var ids = pageProjects.Select(p => p.Id).ToList();
        var latestByProject = await store
            .GetLatestArtifactVersionPipelineByProjectIdsAsync(ids, cancellationToken)
            .ConfigureAwait(false);

        var items = pageProjects
            .Select(p => PipelineProjectItemDto.FromProject(
                p,
                latestByProject.TryGetValue(p.Id, out var tup) ? tup : null))
            .ToList();

        return new CursorPage<PipelineProjectItemDto>
        {
            Items = items,
            HasNext = hasNext,
            NextCursor = hasNext && items.Count > 0 ? pageProjects[^1].Id.ToString() : null,
        };
    }
}
