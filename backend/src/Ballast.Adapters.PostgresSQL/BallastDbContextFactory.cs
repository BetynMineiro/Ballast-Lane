using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Design-time factory so <c>dotnet ef migrations add</c> can create <see cref="BallastDbContext"/>
/// without hosting the full ASP.NET Core app.
/// </summary>
public sealed class BallastDbContextFactory : IDesignTimeDbContextFactory<BallastDbContext>
{
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    public BallastDbContext CreateDbContext(string[] args)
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
        var options = new DbContextOptionsBuilder<BallastDbContext>()
            .UseNpgsql(conn, npgsql =>
                npgsql.MigrationsAssembly(typeof(BallastDbContext).Assembly.GetName().Name!))
            .Options;

        return new BallastDbContext(options);
    }
}
