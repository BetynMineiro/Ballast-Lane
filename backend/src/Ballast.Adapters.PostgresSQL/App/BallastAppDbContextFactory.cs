using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL.App;

/// <summary>
/// Design-time factory so <c>dotnet ef --context BallastAppDbContext</c> can build the context
/// without hosting the full ASP.NET Core app.
/// </summary>
public sealed class BallastAppDbContextFactory : IDesignTimeDbContextFactory<BallastAppDbContext>
{
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    public BallastAppDbContext CreateDbContext(string[] args)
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
        var options = new DbContextOptionsBuilder<BallastAppDbContext>()
            .UseNpgsql(conn, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(BallastAppDbContext).Assembly.GetName().Name!);
                npgsql.MigrationsHistoryTable(BallastProviderSelection.MigrationsHistoryTableName, BallastAppDbContext.SchemaName);
            })
            .Options;

        return new BallastAppDbContext(options);
    }
}
