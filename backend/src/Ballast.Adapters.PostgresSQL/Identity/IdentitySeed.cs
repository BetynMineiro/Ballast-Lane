using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Application.Services.EntityId;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Adapters.PostgresSQL.Identity;

/// <summary>Seed constants for the default admin/client users and roles.</summary>
public static class SeedData
{
    public const string AdminEmail = "admin@admin.com";
    public const string AdminPassword = "Admin@123"; // NOSONAR: seed default only

    public const string ClientEmail = "client@client.com";
    public const string ClientPassword = "Client@123"; // NOSONAR: seed default only

    public const string AdminRoleName = RoleNames.Admin;
    public const string ClientRoleName = RoleNames.Client;
}

/// <summary>
/// Idempotent seed for the Admin + Client roles and the two seed users. Both users land with
/// EmailConfirmed=true and MustResetPassword=false so the documented credentials log in directly.
/// </summary>
public static class IdentitySeed
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var idGenerator = serviceProvider.GetRequiredService<IEntityIdGenerator>();

        await EnsureRoleAsync(roleManager, idGenerator, SeedData.AdminRoleName).ConfigureAwait(false);
        await EnsureRoleAsync(roleManager, idGenerator, SeedData.ClientRoleName, isDefaultForNewUsers: true).ConfigureAwait(false);

        await EnsureUserAsync(userManager, idGenerator, SeedData.AdminEmail, SeedData.AdminPassword, SeedData.AdminRoleName).ConfigureAwait(false);
        await EnsureUserAsync(userManager, idGenerator, SeedData.ClientEmail, SeedData.ClientPassword, SeedData.ClientRoleName).ConfigureAwait(false);
    }

    private static async Task EnsureRoleAsync(
        RoleManager<ApplicationRole> roleManager,
        IEntityIdGenerator idGenerator,
        string roleName,
        bool isDefaultForNewUsers = false)
    {
        if (await roleManager.RoleExistsAsync(roleName).ConfigureAwait(false))
            return;

        var role = new ApplicationRole(roleName)
        {
            Id = idGenerator.NewId(),
            IsDefaultForNewUsers = isDefaultForNewUsers
        };
        await roleManager.CreateAsync(role).ConfigureAwait(false);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        IEntityIdGenerator idGenerator,
        string email,
        string password,
        string roleName)
    {
        var existing = await userManager.FindByEmailAsync(email).ConfigureAwait(false);
        if (existing != null)
        {
            if (!await userManager.IsInRoleAsync(existing, roleName).ConfigureAwait(false))
                await userManager.AddToRoleAsync(existing, roleName).ConfigureAwait(false);
            return;
        }

        var user = new ApplicationUser
        {
            Id = idGenerator.NewId(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow,
            MustResetPassword = false
        };
        var result = await userManager.CreateAsync(user, password).ConfigureAwait(false);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, roleName).ConfigureAwait(false);
    }
}
