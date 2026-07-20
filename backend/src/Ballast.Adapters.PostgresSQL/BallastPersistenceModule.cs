using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Adapters.PostgresSQL.Identity;
using Ballast.Adapters.PostgresSQL.Pipeline;
using Ballast.Adapters.PostgresSQL.Storage;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Interfaces.Storage;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.UserCases.Users.ListUsers;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Registers the unified <see cref="BallastDbContext"/> and all EF-backed stores (Identity +
/// pipeline + storage). Provider selection: EF InMemory when <c>Testing:UseInMemoryDatabase=true</c>
/// (E2E only), PostgreSQL (Npgsql) otherwise.
/// </summary>
public static class BallastPersistenceModule
{
    private const string InMemoryDatabaseName = "ballast";
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    public static IServiceCollection AddBallastPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var useInMemory = string.Equals(configuration["Testing:UseInMemoryDatabase"], "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("Testing__UseInMemoryDatabase"), "true", StringComparison.OrdinalIgnoreCase);

        if (useInMemory)
        {
            // E2E only: fast, isolated store. Unique name per factory so parallel test classes never share state.
            var dbName = configuration["Testing:InMemoryDatabaseName"] ?? InMemoryDatabaseName;
            services.AddDbContext<BallastDbContext>(options => options.UseInMemoryDatabase(dbName));
        }
        else
        {
            var conn = configuration.GetConnectionString("Default") ?? DefaultConnectionString;
            services.AddDbContext<BallastDbContext>(options =>
                options.UseNpgsql(conn, npgsql =>
                    npgsql.MigrationsAssembly(typeof(BallastDbContext).Assembly.GetName().Name!)));
        }

        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IPasswordResetCodeStore, PasswordResetCodeStore>();
        services.AddScoped<IEmailConfirmationTokenStore, EmailConfirmationTokenStore>();
        services.AddScoped<IUserRevocationCheck, UserRevocationCheck>();
        services.AddScoped<IPasswordResetStatusChecker, PasswordResetStatusChecker>();
        services.AddScoped<IUsersWithRolesPageQuery, UsersWithRolesPageQuery>();

        services.AddScoped<IPipelineProjectStore, PipelineProjectStore>();
        services.AddScoped<IPipelineExecutionStore, PipelineExecutionStore>();
        services.AddScoped<IPipelineInputDocumentStore, PipelineInputDocumentStore>();
        services.AddScoped<IPipelineFinalArtifactStore, PipelineFinalArtifactStore>();
        services.AddScoped<IPipelineHtmlPocStore, PipelineHtmlPocStore>();
        services.AddScoped<IStorageService, StorageService>();

        return services;
    }
}
