using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ballast.Tests.E2E.Infrastructure;

namespace Ballast.Tests.E2E.Pipeline;

/// <summary>Exercises the EF-backed HTML-PoC store + file storage (upload → persist → list), the .html
/// content-type guard, and the 401.</summary>
public class HtmlPocsE2ETests : IClassFixture<BallastWebApplicationFactory>, IAsyncLifetime
{
    private readonly BallastWebApplicationFactory _factory;
    private HttpClient _client = null!;

    public HtmlPocsE2ETests(BallastWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync() => _client = await _factory.CreateAuthenticatedClientAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<string> CreateProjectAsync(string name)
    {
        var resp = await _client.PostAsJsonAsync("/v1/ballast/projects",
            new { name, description = "for html pocs", expectedDate = (string?)null });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString()!;
    }

    private static MultipartFormDataContent PocContent(string fileName, string content, string contentType, string kind = "Web")
    {
        var form = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        bytes.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(bytes, "file", fileName);
        form.Add(new StringContent(kind), "kind");
        form.Add(new StringContent("false"), "replaceConfirmed");
        return form;
    }

    [Fact]
    public async Task Upload_Then_List_PersistsHtmlPoc()
    {
        var projectId = await CreateProjectAsync("Html PoC Project");

        var upload = await _client.PostAsync(
            $"/v1/ballast/projects/{projectId}/html-pocs",
            PocContent("index.html", "<html><body>PoC</body></html>", "text/html"));

        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        using (var doc = JsonDocument.Parse(await upload.Content.ReadAsStringAsync()))
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());

        var list = await _client.GetAsync($"/v1/ballast/projects/{projectId}/html-pocs");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Contains("index.html", await list.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Upload_NonHtmlFile_Returns400()
    {
        var projectId = await CreateProjectAsync("Html PoC Guard Project");

        var upload = await _client.PostAsync(
            $"/v1/ballast/projects/{projectId}/html-pocs",
            PocContent("notes.txt", "plain", "text/plain"));

        Assert.Equal(HttpStatusCode.BadRequest, upload.StatusCode);
    }

    [Fact]
    public async Task Upload_WithoutToken_Returns401()
    {
        using var anon = _factory.CreateClient();
        var resp = await anon.PostAsync(
            $"/v1/ballast/projects/{Guid.NewGuid()}/html-pocs",
            PocContent("index.html", "<html></html>", "text/html"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }
}
