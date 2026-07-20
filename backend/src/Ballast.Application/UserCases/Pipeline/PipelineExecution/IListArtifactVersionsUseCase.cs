using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;

namespace Ballast.Application.UserCases.Pipeline.PipelineExecution;

public interface IListArtifactVersionsUseCase
{
    Task<CursorPage<ArtifactVersionItemDto>?> ExecuteAsync(Guid projectId, PagedRequest request, CancellationToken cancellationToken = default);
}
