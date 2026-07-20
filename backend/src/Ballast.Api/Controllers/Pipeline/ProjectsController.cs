using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Ballast.Application.UserCases.Pipeline.Projects;
using Ballast.CrossCutting.RequestObjects;
using Ballast.CrossCutting.ResultObjects;
using Ballast.CrossCutting.Validation;

namespace Ballast.Api.Controllers.Pipeline;

[ApiController]
[Route("v1/ballast/projects")]
[Produces("application/json")]
[EnableRateLimiting("api")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ProjectsController(
    ICreatePipelineProjectUseCase createUseCase,
    IUpdatePipelineProjectUseCase updateUseCase,
    IListPipelineProjectsUseCase listUseCase,
    IGetPipelineProjectUseCase getUseCase,
    IDeletePipelineProjectUseCase deleteUseCase,
    IRestorePipelineProjectUseCase restoreUseCase,
    IValidationErrorCollector errorCollector) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(Result<PipelineProjectItemDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<PipelineProjectItemDto>>> Create([FromBody] CreatePipelineProjectRequest request, CancellationToken cancellationToken)
    {
        var item = await createUseCase.ExecuteAsync(request, cancellationToken);
        if (item == null)
            return Ok(Result<PipelineProjectItemDto>.Ok(null!));
        return CreatedAtAction(nameof(Get), new { id = item.Id }, Result<PipelineProjectItemDto>.Ok(item));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Result<PipelineProjectItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<PipelineProjectItemDto>>> Update(Guid id, [FromBody] UpdatePipelineProjectRequest request, CancellationToken cancellationToken)
    {
        errorCollector.Clear();
        var item = await updateUseCase.ExecuteAsync(id, request, cancellationToken);
        if (errorCollector.HasErrors)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors()));
        if (item == null)
            return NotFound();
        return Ok(Result<PipelineProjectItemDto>.Ok(item));
    }

    /// <summary>
    /// Cursor-paginated project list (newest first). Query: pageSize, cursor (last project id),
    /// searchText, activeState (All|Active|Inactive).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(Result<CursorPage<PipelineProjectItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Result<CursorPage<PipelineProjectItemDto>>>> List(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var cursor = request.Cursor;
        if (!string.IsNullOrWhiteSpace(cursor) && !Guid.TryParse(cursor, out _))
            return Ok(Result<CursorPage<PipelineProjectItemDto>>.Fail(["Cursor must be a valid GUID."]));

        var page = await listUseCase.ExecuteAsync(
            string.IsNullOrWhiteSpace(request.SearchText) ? null : request.SearchText.Trim(),
            request.ActiveState,
            cursor,
            request.PageSize,
            cancellationToken);
        return Ok(Result<CursorPage<PipelineProjectItemDto>>.Ok(page));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Result<PipelineProjectItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<PipelineProjectItemDto>>> Get(Guid id, CancellationToken cancellationToken)
    {
        errorCollector.Clear();
        var item = await getUseCase.ExecuteAsync(id, cancellationToken);
        if (errorCollector.HasErrors)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors()));
        if (item == null)
            return NotFound();
        return Ok(Result<PipelineProjectItemDto>.Ok(item));
    }

    [HttpPatch("{id:guid}/restore")]
    [ProducesResponseType(typeof(Result<PipelineProjectItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<PipelineProjectItemDto>>> Restore(Guid id, CancellationToken cancellationToken)
    {
        errorCollector.Clear();
        var item = await restoreUseCase.ExecuteAsync(id, cancellationToken);
        if (errorCollector.HasErrors)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors()));
        if (item == null)
            return NotFound();
        return Ok(Result<PipelineProjectItemDto>.Ok(item));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(Result<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Result<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<bool>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        errorCollector.Clear();
        var ok = await deleteUseCase.ExecuteAsync(id, cancellationToken);
        if (errorCollector.HasErrors)
            return BadRequest(Result<object>.Fail(errorCollector.GetErrors()));
        if (!ok)
            return NotFound();
        return Ok(Result<bool>.Ok(true));
    }
}
