using Ballast.Application.UserCases.Pipeline.ProjectInputs;

namespace Ballast.Application.UserCases.Pipeline.ProjectFinalArtifacts;

public interface IUploadPipelineFinalArtifactsUseCase
{
    Task<UploadPipelineFinalArtifactsResponseDto?> ExecuteAsync(
        Guid projectId,
        IReadOnlyList<InputFileChunk> files,
        CancellationToken cancellationToken = default);
}
