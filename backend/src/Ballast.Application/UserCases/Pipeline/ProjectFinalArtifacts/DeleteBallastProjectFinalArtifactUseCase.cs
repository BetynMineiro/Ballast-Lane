using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Interfaces.Storage;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Pipeline.ProjectFinalArtifacts;

public sealed class DeletePipelineFinalArtifactUseCase(
    IPipelineProjectStore projectStore,
    IPipelineFinalArtifactStore artifactStore,
    IStorageService storage,
    IValidator<PipelineFinalArtifactIdQuery> validator,
    IValidationErrorCollector errorCollector) : IDeletePipelineFinalArtifactUseCase
{
    public async Task<bool> ExecuteAsync(Guid projectId, Guid documentId, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(new PipelineFinalArtifactIdQuery(projectId, documentId));
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return false;
        }

        var project = await projectStore.GetByIdAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (project == null)
            return false;

        var doc = await artifactStore.GetByIdAsync(projectId, documentId, cancellationToken).ConfigureAwait(false);
        if (doc == null)
            return false;

        await storage.DeleteObjectAsync(doc.StorageObjectPath, cancellationToken).ConfigureAwait(false);
        return await artifactStore.DeleteAsync(projectId, documentId, cancellationToken).ConfigureAwait(false);
    }
}
