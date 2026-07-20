using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.UserCases.Pipeline;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Pipeline.Projects;

public class DeletePipelineProjectUseCase(
    IPipelineProjectStore store,
    IValidator<PipelineProjectIdQuery> validator,
    IValidationErrorCollector errorCollector,
    ICurrentUserContext currentUser) : IDeletePipelineProjectUseCase
{
    public async Task<bool> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(new PipelineProjectIdQuery(id));
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return false;
        }

        var userId = currentUser.UserId ?? Guid.Empty;
        return await store.SoftDeleteAsync(id, userId, cancellationToken).ConfigureAwait(false);
    }
}
