using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Adapters.PostgresSQL.Identity;
using Ballast.Adapters.PostgresSQL.Identity.Stores;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.UserCases.Users.ListUsers;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Registers <see cref="Identity.BallastIdentityDbContext"/> (schema <c>identity</c>), the
/// EF-backed auth stores, and ASP.NET Core Identity itself.
/// </summary>
/// <remarks>
/// This class sits in the assembly's root namespace on purpose, although the file lives in
/// <c>Identity/</c>: the persistence modules are the assembly's public composition surface, and
/// keeping them here means <c>Ballast.Api/BallastApiModule.cs</c> needs no extra using.
/// </remarks>
public static class IdentityPersistenceModule
{
    public static IServiceCollection AddBallastIdentityPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BallastIdentityDbContext>(options =>
            BallastProviderSelection.Configure(options, configuration, "identity", BallastIdentityDbContext.SchemaName));

        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IPasswordResetCodeStore, PasswordResetCodeStore>();
        services.AddScoped<IEmailConfirmationTokenStore, EmailConfirmationTokenStore>();
        services.AddScoped<IUserRevocationCheck, UserRevocationCheck>();
        services.AddScoped<IPasswordResetStatusChecker, PasswordResetStatusChecker>();
        services.AddScoped<IUsersWithRolesPageQuery, UsersWithRolesPageQuery>();

        return services;
    }

    public static IServiceCollection AddBallastIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<ApplicationUser>(ConfigureIdentity)
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<BallastIdentityDbContext>()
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
