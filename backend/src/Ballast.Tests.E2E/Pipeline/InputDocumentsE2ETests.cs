using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ballast.Tests.E2E.Infrastructure;

namespace Ballast.Tests.E2E.Pipeline;

/// <summary>
/// Exercises the EF-backed input-document store + file storage end to end (upload → persist →
/// list), plus the anonymous rejection. Covers PipelineInputDocumentStore + StorageService.
/// </summary>
public class InputDocumentsE2ETests : IClassFixture<BallastWebApplicationFactory>, IAsyncLifetime
{
    private readonly BallastWebApplicationFactory _factory;
    private HttpClient _client = null!;

    public InputDocumentsE2ETests(BallastWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync() => _client = await _factory.CreateAuthenticatedClientAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<string> CreateProjectAsync(string name)
    {
        var resp = await _client.PostAsJsonAsync("/v1/ballast/projects",
            new { name, description = "for input upload", expectedDate = (string?)null });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString()!;
    }

    private static MultipartFormDataContent FileContent(string fileName, string content)
    {
        var form = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        bytes.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(bytes, "files", fileName);
        return form;
    }

    [Fact]
    public async Task Upload_Then_List_PersistsInputDocument()
    {
        var projectId = await CreateProjectAsync("Input Upload Project");

        var upload = await _client.PostAsync(
            $"/v1/ballast/projects/{projectId}/inputs", FileContent("req.txt", "requirement text"));

        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        using (var doc = JsonDocument.Parse(await upload.Content.ReadAsStringAsync()))
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());

        var list = await _client.GetAsync($"/v1/ballast/projects/{projectId}/inputs");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var body = await list.Content.ReadAsStringAsync();
        Assert.Contains("req.txt", body);
    }

    [Fact]
    public async Task Upload_WithoutToken_Returns401()
    {
        // A project id is irrelevant — the route requires a JWT before it runs.
        using var anon = _factory.CreateClient();
        var resp = await anon.PostAsync(
            $"/v1/ballast/projects/{Guid.NewGuid()}/inputs", FileContent("x.txt", "y"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }
}
