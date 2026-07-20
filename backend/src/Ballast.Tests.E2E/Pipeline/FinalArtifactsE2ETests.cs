using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ballast.Tests.E2E.Infrastructure;

namespace Ballast.Tests.E2E.Pipeline;

/// <summary>Exercises the EF-backed final-artifact store + file storage (upload → persist → list) + 401.</summary>
public class FinalArtifactsE2ETests : IClassFixture<BallastWebApplicationFactory>, IAsyncLifetime
{
    private readonly BallastWebApplicationFactory _factory;
    private HttpClient _client = null!;

    public FinalArtifactsE2ETests(BallastWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync() => _client = await _factory.CreateAuthenticatedClientAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<string> CreateProjectAsync(string name)
    {
        var resp = await _client.PostAsJsonAsync("/v1/ballast/projects",
            new { name, description = "for final artifacts", expectedDate = (string?)null });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString()!;
    }

    private static MultipartFormDataContent FileContent(string fileName, string content, string contentType)
    {
        var form = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        bytes.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(bytes, "files", fileName);
        return form;
    }

    [Fact]
    public async Task Upload_Then_List_PersistsFinalArtifact()
    {
        var projectId = await CreateProjectAsync("Final Artifact Project");

        var upload = await _client.PostAsync(
            $"/v1/ballast/projects/{projectId}/final-artifacts",
            FileContent("documentation.md", "# Docs", "text/markdown"));

        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        using (var doc = JsonDocument.Parse(await upload.Content.ReadAsStringAsync()))
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());

        var list = await _client.GetAsync($"/v1/ballast/projects/{projectId}/final-artifacts");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Contains("documentation.md", await list.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Upload_WithoutToken_Returns401()
    {
        using var anon = _factory.CreateClient();
        var resp = await anon.PostAsync(
            $"/v1/ballast/projects/{Guid.NewGuid()}/final-artifacts",
            FileContent("x.md", "y", "text/markdown"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }
}
