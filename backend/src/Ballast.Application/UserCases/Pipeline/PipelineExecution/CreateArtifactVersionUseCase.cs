using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Services.EntityId;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Application.UserCases.Pipeline.PipelineExecution;

public sealed class CreateArtifactVersionUseCase(
    IPipelineExecutionStore pipelineStore,
    IEntityIdGenerator idGenerator,
    ICurrentUserContext currentUser) : ICreateArtifactVersionUseCase
{
    public async Task<ArtifactVersionItemDto?> ExecuteAsync(
        Guid projectId,
        CreateArtifactVersionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await pipelineStore.ProjectExistsActiveAsync(projectId, cancellationToken).ConfigureAwait(false))
            return null;

        if (request.ParentVersionId is { } parentId)
        {
            var parent = await pipelineStore.GetVersionForProjectAsync(projectId, parentId, cancellationToken).ConfigureAwait(false);
            if (parent == null)
                return null;
        }

        var userId = currentUser.UserId ?? Guid.Empty;
        var next = await pipelineStore.GetMaxVersionNumberAsync(projectId, cancellationToken).ConfigureAwait(false) + 1;
        var entity = new ArtifactVersion
        {
            Id = idGenerator.NewId(),
            PipelineProjectId = projectId,
            VersionNumber = next,
            ParentVersionId = request.ParentVersionId,
            ChangeSummary = string.IsNullOrWhiteSpace(request.ChangeSummary) ? null : request.ChangeSummary.Trim(),
            PipelineStatus = PipelineRunStatus.Idle,
            CurrentStepIndex = 0,
        };
        entity.SetCreatedBy(userId);
        var created = await pipelineStore.AddVersionAsync(entity, cancellationToken).ConfigureAwait(false);
        return PipelineExecutionStatusHelper.ToItemDto(created);
    }
}
