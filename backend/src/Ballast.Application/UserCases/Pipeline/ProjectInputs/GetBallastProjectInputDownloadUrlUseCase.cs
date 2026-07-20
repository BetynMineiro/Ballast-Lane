using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Interfaces.Storage;
using Ballast.CrossCutting.Validation;

namespace Ballast.Application.UserCases.Pipeline.ProjectInputs;

public sealed class GetPipelineInputDownloadUrlUseCase(
    IPipelineProjectStore projectStore,
    IPipelineInputDocumentStore documentStore,
    IStorageService storage,
    IValidator<PipelineInputDocumentIdQuery> validator,
    IValidationErrorCollector errorCollector) : IGetPipelineInputDownloadUrlUseCase
{
    private static readonly TimeSpan SignedUrlDuration = TimeSpan.FromHours(1);

    public async Task<PipelineInputDownloadDto?> ExecuteAsync(
        Guid projectId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(new PipelineInputDocumentIdQuery(projectId, documentId));
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return null;
        }

        var project = await projectStore.GetByIdAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (project == null)
            return null;

        var doc = await documentStore.GetByIdAsync(projectId, documentId, cancellationToken).ConfigureAwait(false);
        if (doc == null)
            return null;

        var url = await storage.GetSignedUrlAsync(
            doc.StorageObjectPath,
            SignedUrlDuration,
            doc.OriginalFileName,
            cancellationToken).ConfigureAwait(false);
        return new PipelineInputDownloadDto(url ?? "");
    }
}
