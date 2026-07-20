using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.UserCases.Pipeline;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Pipeline.Projects;

/// <summary>Clears soft-delete on a Ballast project so it becomes active again.</summary>
public class RestorePipelineProjectUseCase(
    IPipelineProjectStore store,
    IValidator<PipelineProjectIdQuery> validator,
    IValidationErrorCollector errorCollector,
    ICurrentUserContext currentUser) : IRestorePipelineProjectUseCase
{
    public async Task<PipelineProjectItemDto?> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(new PipelineProjectIdQuery(id));
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return null;
        }

        var userId = currentUser.UserId ?? Guid.Empty;
        var restored = await store.RestoreAsync(id, userId, cancellationToken).ConfigureAwait(false);
        if (restored == null)
            return null;
        var latestByProject = await store.GetLatestArtifactVersionPipelineByProjectIdsAsync([id], cancellationToken).ConfigureAwait(false);
        return PipelineProjectItemDto.FromProject(
            restored,
            latestByProject.TryGetValue(id, out var tup) ? tup : null);
    }
}
