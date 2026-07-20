namespace Ballast.Application.UserCases.Pipeline.ProjectFinalArtifacts;

public interface IListPipelineFinalArtifactsUseCase
{
    Task<IReadOnlyList<PipelineFinalArtifactItemDto>?> ExecuteAsync(Guid projectId, CancellationToken cancellationToken = default);
}
