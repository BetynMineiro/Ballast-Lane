using Ballast.Application.CurrentUserContext;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Services.EntityId;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Application.UserCases.Pipeline.Projects;

public class CreatePipelineProjectUseCase(
    IPipelineProjectStore store,
    IEntityIdGenerator idGenerator,
    IValidator<CreatePipelineProjectRequest> validator,
    IValidationErrorCollector errorCollector,
    ICurrentUserContext currentUser) : ICreatePipelineProjectUseCase
{
    public async Task<PipelineProjectItemDto?> ExecuteAsync(CreatePipelineProjectRequest request, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            return null;
        }

        var userId = currentUser.UserId ?? Guid.Empty;
        var entity = new PipelineProject
        {
            Id = idGenerator.NewId(),
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            ExpectedDate = request.ExpectedDate,
            DeletedAtUtc = (request.IsActive ?? true) ? null : DateTime.UtcNow
        };
        entity.SetCreatedBy(userId);

        var created = await store.CreateAsync(entity, cancellationToken).ConfigureAwait(false);
        return PipelineProjectItemDto.FromProject(created, null);
    }
}
