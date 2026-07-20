using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;

namespace Ballast.Application.UserCases.Pipeline.Projects;

public interface IListPipelineProjectsUseCase
{
    /// <summary>
    /// Cursor-paginated project list (newest first). <paramref name="cursor"/> is the last
    /// returned project id; pass null for the first page. <paramref name="pageSize"/> is clamped 1..500.
    /// </summary>
    Task<CursorPage<PipelineProjectItemDto>> ExecuteAsync(
        string? searchText,
        ActiveState activeState,
        string? cursor,
        int pageSize,
        CancellationToken cancellationToken = default);
}
