namespace Ballast.Application.UserCases.Pipeline.ProjectInputs;

public record UploadPipelineInputDocumentsResponseDto(
    IReadOnlyList<PipelineInputUploadItemResultDto> Results);
