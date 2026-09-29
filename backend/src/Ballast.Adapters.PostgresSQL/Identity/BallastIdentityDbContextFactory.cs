using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL.Identity;

/// <summary>
/// Design-time factory so <c>dotnet ef --context BallastIdentityDbContext</c> can build the
/// context without hosting the full ASP.NET Core app.
/// </summary>
public sealed class BallastIdentityDbContextFactory : IDesignTimeDbContextFactory<BallastIdentityDbContext>
{
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    public BallastIdentityDbContext CreateDbContext(string[] args)
    {
        var basePath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../Ballast.Api"));
        if (!Directory.Exists(basePath))
            basePath = Directory.GetCurrentDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var conn = configuration.GetConnectionString("Default") ?? DefaultConnectionString;
        var options = new DbContextOptionsBuilder<BallastIdentityDbContext>()
            .UseNpgsql(conn, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(BallastIdentityDbContext).Assembly.GetName().Name!);
                npgsql.MigrationsHistoryTable(BallastProviderSelection.MigrationsHistoryTableName, BallastIdentityDbContext.SchemaName);
            })
            .Options;

        return new BallastIdentityDbContext(options);
    }
}
