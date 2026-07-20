using Ballast.Application.UserCases.Pipeline.ProjectInputs;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Application.UserCases.Pipeline.ProjectHtmlPocs;

public interface IUploadPipelineHtmlPocUseCase
{
    Task<UploadPipelineHtmlPocExecutionResult?> ExecuteAsync(
        Guid projectId,
        HtmlPocKind kind,
        InputFileChunk file,
        bool replaceConfirmed,
        CancellationToken cancellationToken = default);
}
