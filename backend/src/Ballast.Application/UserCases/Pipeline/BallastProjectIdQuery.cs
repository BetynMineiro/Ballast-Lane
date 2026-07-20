namespace Ballast.Application.UserCases.Pipeline;

/// <summary>Route/query scope: a Ballast project id (e.g. GET/DELETE project, list inputs).</summary>
public readonly record struct PipelineProjectIdQuery(Guid ProjectId);
