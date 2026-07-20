using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.UserCases.Pipeline;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Pipeline.Projects;

public class GetPipelineProjectUseCase(
    IPipelineProjectStore store,
    IValidator<PipelineProjectIdQuery> validator,
    IValidationErrorCollector errorCollector) : IGetPipelineProjectUseCase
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

        var p = await store.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (p == null)
            return null;
        var latestByProject = await store.GetLatestArtifactVersionPipelineByProjectIdsAsync([id], cancellationToken).ConfigureAwait(false);
        return PipelineProjectItemDto.FromProject(
            p,
            latestByProject.TryGetValue(id, out var tup) ? tup : null);
    }
}
