using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Ballast.Tests.E2E.Infrastructure;

public class BallastWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@admin.com";
    public const string AdminPassword = "Admin@123";
    public const string ClientEmail = "client@client.com";
    public const string ClientPassword = "Client@123";

    // Unique per factory instance so parallel test classes never share the InMemory identity store.
    private readonly string _dbName = "ballast-auth-" + Guid.NewGuid().ToString("N");

    private Dictionary<string, string?> TestConfig => new()
    {
        ["RateLimit:Api:PermitLimit"] = "1000",
        ["RateLimit:Api:WindowSeconds"] = "60",
        ["RateLimit:Auth:PermitLimit"] = "1000",
        ["RateLimit:Auth:WindowSeconds"] = "60",
        ["Testing:UseInMemoryDatabase"] = "true",
        ["Testing:InMemoryDatabaseName"] = _dbName,
        ["Storage:ApiBaseUrl"] = "http://localhost",
        ["Jwt:SecretKey"] = "Ballast-E2E-Test-Jwt-SecretKey-Minimum-32-Characters",
        ["Jwt:Issuer"] = "ballast",
        ["Jwt:Audience"] = "ballast",
        ["Jwt:ExpirationMinutes"] = "30",
        ["LoginNotification:Enabled"] = "true",
        ["LoginNotification:TokenSigningKey"] = "DEV_ONLY_Ballast-E2E-Login-Alert-Signing-Key-32chars",
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config => config.AddInMemoryCollection(TestConfig));
        return base.CreateHost(builder);
    }

    /// <summary>Logs in and returns the Bearer access token for the given credentials (seeded admin by default).</summary>
    public async Task<string> GetAccessTokenAsync(string email, string password)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/v1/ballast/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    /// <summary>Creates an HttpClient with a Bearer token for the seeded admin (or the supplied credentials).</summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email = AdminEmail, string password = AdminPassword)
    {
        var token = await GetAccessTokenAsync(email, password);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
