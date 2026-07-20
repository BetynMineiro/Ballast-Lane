using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Application.Interfaces.Auth;
using Ballast.Tests.E2E.Infrastructure;

namespace Ballast.Tests.E2E.Auth;

/// <summary>
/// End-to-end coverage of the ported authentication mechanism: register → confirm → login → refresh →
/// forgot/reset → profile → admin user CRUD → roles → route protection.
/// Confirmation/reset codes are only logged by the email stub, so tests seed a known code directly
/// through the token store (a legitimate seam) and drive the public endpoint with it.
/// </summary>
public class AuthFlowE2ETests(BallastWebApplicationFactory factory) : IClassFixture<BallastWebApplicationFactory>
{
    private readonly BallastWebApplicationFactory _factory = factory;

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@ballast.test";
    private const string StrongPassword = "Passw0rd!";

    private HttpClient Client() => _factory.CreateClient();

    private async Task<Guid> RegisterAsync(HttpClient client, string email, string password)
    {
        var userName = "user-" + Guid.NewGuid().ToString("N");
        var resp = await client.PostAsJsonAsync("/v1/ballast/auth/register", new { email, userName, password });
        Assert.True(resp.StatusCode == HttpStatusCode.OK, await resp.Content.ReadAsStringAsync());
        var root = await ReadDataAsync(resp);
        return root.GetProperty("userId").GetGuid();
    }

    private async Task SeedEmailCodeAsync(Guid userId, string code)
    {
        using var scope = _factory.Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IEmailConfirmationTokenStore>();
        await store.SaveAsync(userId, code, DateTime.UtcNow.AddMinutes(15));
    }

    private async Task SeedResetCodeAsync(Guid userId, string code)
    {
        using var scope = _factory.Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IPasswordResetCodeStore>();
        await store.SaveAsync(userId, code, DateTime.UtcNow.AddMinutes(15));
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage resp)
    {
        var json = await resp.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("data").Clone();
    }

    [Fact]
    public async Task Register_Then_Confirm_Then_Login_Refresh_Works()
    {
        var client = Client();
        var email = UniqueEmail();
        var userId = await RegisterAsync(client, email, StrongPassword);

        // Login before confirmation is rejected.
        var beforeConfirm = await client.PostAsJsonAsync("/v1/ballast/auth/login", new { email, password = StrongPassword });
        Assert.Equal(HttpStatusCode.BadRequest, beforeConfirm.StatusCode);

        // Confirm using a seeded code.
        await SeedEmailCodeAsync(userId, "CONFIRM1");
        var confirm = await client.PostAsJsonAsync("/v1/ballast/auth/confirm-email", new { email, code = "CONFIRM1" });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        // Login now succeeds and returns tokens.
        var login = await client.PostAsJsonAsync("/v1/ballast/auth/login", new { email, password = StrongPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginData = await ReadDataAsync(login);
        var accessToken = loginData.GetProperty("accessToken").GetString();
        var refreshToken = loginData.GetProperty("refreshToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));

        // Refresh rotates the tokens.
        var refresh = await client.PostAsJsonAsync("/v1/ballast/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var refreshData = await ReadDataAsync(refresh);
        Assert.False(string.IsNullOrWhiteSpace(refreshData.GetProperty("accessToken").GetString()));

        // The consumed refresh token cannot be reused.
        var reuse = await client.PostAsJsonAsync("/v1/ballast/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_Then_Reset_LetsUserLoginWithNewPassword()
    {
        var client = Client();
        var email = UniqueEmail();
        var userId = await RegisterAsync(client, email, StrongPassword);
        await SeedEmailCodeAsync(userId, "CONFIRM2");
        await client.PostAsJsonAsync("/v1/ballast/auth/confirm-email", new { email, code = "CONFIRM2" });

        var forgot = await client.PostAsJsonAsync("/v1/ballast/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);

        const string newPassword = "NewPassw0rd!";
        await SeedResetCodeAsync(userId, "RESET123");
        var reset = await client.PostAsJsonAsync("/v1/ballast/auth/reset-password", new { email, code = "RESET123", newPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        var loginOld = await client.PostAsJsonAsync("/v1/ballast/auth/login", new { email, password = StrongPassword });
        Assert.Equal(HttpStatusCode.BadRequest, loginOld.StatusCode);

        var loginNew = await client.PostAsJsonAsync("/v1/ballast/auth/login", new { email, password = newPassword });
        Assert.Equal(HttpStatusCode.OK, loginNew.StatusCode);
    }

    [Fact]
    public async Task Profile_Me_Get_And_Update_Works()
    {
        var client = await _factory.CreateAuthenticatedClientAsync(BallastWebApplicationFactory.ClientEmail, BallastWebApplicationFactory.ClientPassword);

        var me = await client.GetAsync("/v1/ballast/users/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meData = await ReadDataAsync(me);
        Assert.Equal(BallastWebApplicationFactory.ClientEmail, meData.GetProperty("email").GetString());

        var update = await client.PutAsJsonAsync("/v1/ballast/users/me", new { userName = "Renamed Client" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await ReadDataAsync(update);
        Assert.Equal("Renamed Client", updated.GetProperty("userName").GetString());
    }

    [Fact]
    public async Task Admin_Can_CRUD_Users()
    {
        var admin = await _factory.CreateAuthenticatedClientAsync();
        var email = UniqueEmail();

        var create = await admin.PostAsJsonAsync("/v1/ballast/users", new { email, userName = "Made By Admin", password = StrongPassword, roles = new[] { "Client" } });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await ReadDataAsync(create);
        var newId = created.GetProperty("id").GetGuid();

        var get = await admin.GetAsync($"/v1/ballast/users/{newId}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var list = await admin.GetAsync("/v1/ballast/users?pageSize=50");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var changePw = await admin.PatchAsJsonAsync($"/v1/ballast/users/{newId}/password", new { newPassword = "AdminSet1!" });
        Assert.Equal(HttpStatusCode.NoContent, changePw.StatusCode);

        var del = await admin.DeleteAsync($"/v1/ballast/users/{newId}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        var restore = await admin.PatchAsync($"/v1/ballast/users/{newId}/restore", content: null);
        Assert.Equal(HttpStatusCode.NoContent, restore.StatusCode);
    }

    [Fact]
    public async Task Roles_List_Returns_Admin_And_Client()
    {
        var admin = await _factory.CreateAuthenticatedClientAsync();
        var resp = await admin.GetAsync("/v1/ballast/roles?pageSize=50");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var data = await ReadDataAsync(resp);
        var names = data.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()).ToList();
        Assert.Contains("Admin", names);
        Assert.Contains("Client", names);
    }

    [Fact]
    public async Task RouteProtection_Unauthenticated_Gets401_Client_Gets403_OnAdminAction()
    {
        // Unauthenticated pipeline call → 401.
        var anon = Client();
        var anonResp = await anon.GetAsync("/v1/ballast/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, anonResp.StatusCode);

        // Client token → pipeline read OK, admin action forbidden.
        var client = await _factory.CreateAuthenticatedClientAsync(BallastWebApplicationFactory.ClientEmail, BallastWebApplicationFactory.ClientPassword);
        var clientProjects = await client.GetAsync("/v1/ballast/projects");
        Assert.Equal(HttpStatusCode.OK, clientProjects.StatusCode);

        var createUser = await client.PostAsJsonAsync("/v1/ballast/users", new { email = UniqueEmail(), userName = "X", password = StrongPassword });
        Assert.Equal(HttpStatusCode.Forbidden, createUser.StatusCode);

        // Admin token → admin action allowed.
        var admin = await _factory.CreateAuthenticatedClientAsync();
        var adminCreate = await admin.PostAsJsonAsync("/v1/ballast/users", new { email = UniqueEmail(), userName = "Y", password = StrongPassword });
        Assert.Equal(HttpStatusCode.Created, adminCreate.StatusCode);
    }
}
