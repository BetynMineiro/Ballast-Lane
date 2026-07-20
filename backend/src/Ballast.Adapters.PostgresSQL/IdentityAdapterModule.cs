using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Registers ASP.NET Core Identity against the unified <see cref="BallastDbContext"/>.
/// The DbContext itself is registered by <see cref="BallastPersistenceModule.AddBallastPersistence"/>.
/// </summary>
public static class IdentityAdapterModule
{
    public static IServiceCollection AddBallastIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<ApplicationUser>(ConfigureIdentity)
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<BallastDbContext>()
            .AddDefaultTokenProviders()
            .AddSignInManager();
        services.Configure<PasswordHasherOptions>(ConfigurePasswordHasher);

        return services;
    }

    private static void ConfigureIdentity(IdentityOptions options)
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    }

    /// <summary>PBKDF2-SHA512 / 600k iterations (OWASP 2025 minimum).</summary>
    private static void ConfigurePasswordHasher(PasswordHasherOptions options)
    {
        options.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
        options.IterationCount = 600_000;
    }
}
