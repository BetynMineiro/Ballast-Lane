using Moq;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.UserCases.Pipeline.Projects;
using Ballast.CrossCutting.RequestObjects;
using Ballast.Domain.Entities.Pipeline;

namespace Ballast.Tests.Application.Pipeline;

public class ListBallastProjectsUseCaseTests
{
    private readonly Mock<IPipelineProjectStore> _storeMock = new();

    private ListPipelineProjectsUseCase CreateUseCase() => new(_storeMock.Object);

    private static PipelineProject MakeProject(string name, bool deleted = false) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = null,
        ExpectedDate = null,
        CreatedAtUtc = DateTime.UtcNow,
        DeletedAtUtc = deleted ? DateTime.UtcNow : null
    };

    private void SetupGetAll(IReadOnlyList<PipelineProject> projects)
    {
        _storeMock
            .Setup(x => x.GetAllAsync(It.IsAny<string?>(), It.IsAny<ActiveState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(projects);
        _storeMock
            .Setup(x => x.GetLatestArtifactVersionPipelineByProjectIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (Guid VersionId, PipelineRunStatus PipelineStatus)>());
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsMappedItems_WithNoLatestPipeline()
    {
        var project = MakeProject("Alpha");
        SetupGetAll([project]);

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 10);

        Assert.Single(result.Items);
        Assert.Equal("Alpha", result.Items[0].Name);
        Assert.Null(result.Items[0].LatestArtifactVersionId);
        Assert.Null(result.Items[0].LatestPipelineStatus);
    }

    [Fact]
    public async Task ExecuteAsync_WhenLatestPipelineExists_MapsStatusAndVersionId()
    {
        var project = MakeProject("Beta");
        var versionId = Guid.NewGuid();
        _storeMock
            .Setup(x => x.GetAllAsync(It.IsAny<string?>(), It.IsAny<ActiveState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([project]);
        _storeMock
            .Setup(x => x.GetLatestArtifactVersionPipelineByProjectIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (Guid VersionId, PipelineRunStatus PipelineStatus)>
            {
                [project.Id] = (versionId, PipelineRunStatus.Completed)
            });

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 10);

        Assert.Single(result.Items);
        Assert.Equal(versionId, result.Items[0].LatestArtifactVersionId);
        Assert.Equal("Completed", result.Items[0].LatestPipelineStatus);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDeletedProject_IsActiveIsFalse()
    {
        var project = MakeProject("Deleted", deleted: true);
        SetupGetAll([project]);

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 10);

        Assert.Single(result.Items);
        Assert.False(result.Items[0].IsActive);
    }

    [Fact]
    public async Task ExecuteAsync_PassesSearchTextAndActiveStateToStore()
    {
        _storeMock
            .Setup(x => x.GetAllAsync("search", ActiveState.Active, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _storeMock
            .Setup(x => x.GetLatestArtifactVersionPipelineByProjectIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (Guid VersionId, PipelineRunStatus PipelineStatus)>());

        await CreateUseCase().ExecuteAsync("search", ActiveState.Active, null, 10);

        _storeMock.Verify(x => x.GetAllAsync("search", ActiveState.Active, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_PassesAllProjectIdsToLatestArtifactLookup()
    {
        var p1 = MakeProject("P1");
        var p2 = MakeProject("P2");
        _storeMock
            .Setup(x => x.GetAllAsync(It.IsAny<string?>(), It.IsAny<ActiveState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([p1, p2]);
        _storeMock
            .Setup(x => x.GetLatestArtifactVersionPipelineByProjectIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (Guid VersionId, PipelineRunStatus PipelineStatus)>());

        await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 10);

        _storeMock.Verify(x => x.GetLatestArtifactVersionPipelineByProjectIdsAsync(
            It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(p1.Id) && ids.Contains(p2.Id) && ids.Count == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsEmptyList_WhenNoProjects()
    {
        SetupGetAll([]);

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 10);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task ExecuteAsync_FirstPage_SetsHasNextAndNextCursor()
    {
        var p1 = MakeProject("P1");
        var p2 = MakeProject("P2");
        var p3 = MakeProject("P3");
        SetupGetAll([p1, p2, p3]);

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 2);

        Assert.Equal(2, result.Items.Count);
        Assert.True(result.HasNext);
        Assert.Equal(p2.Id.ToString(), result.NextCursor);
    }

    [Fact]
    public async Task ExecuteAsync_LastPage_HasNoNextCursor()
    {
        var p1 = MakeProject("P1");
        var p2 = MakeProject("P2");
        SetupGetAll([p1, p2]);

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, null, 2);

        Assert.Equal(2, result.Items.Count);
        Assert.False(result.HasNext);
        Assert.Null(result.NextCursor);
    }

    [Fact]
    public async Task ExecuteAsync_WithCursor_ReturnsItemsAfterCursor()
    {
        var p1 = MakeProject("P1");
        var p2 = MakeProject("P2");
        var p3 = MakeProject("P3");
        SetupGetAll([p1, p2, p3]);

        var result = await CreateUseCase().ExecuteAsync(null, ActiveState.All, p2.Id.ToString(), 2);

        Assert.Single(result.Items);
        Assert.Equal("P3", result.Items[0].Name);
        Assert.False(result.HasNext);
    }

    [Fact]
    public async Task ExecuteAsync_WithUnknownCursor_ReturnsEmpty()
    {
        SetupGetAll([MakeProject("P1"), MakeProject("P2")]);

        var result = await CreateUseCase()
            .ExecuteAsync(null, ActiveState.All, Guid.NewGuid().ToString(), 10);

        Assert.Empty(result.Items);
        Assert.False(result.HasNext);
    }
}
