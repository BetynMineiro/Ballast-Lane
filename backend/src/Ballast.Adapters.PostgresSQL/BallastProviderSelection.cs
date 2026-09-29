using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Provider selection shared by both DbContexts: EF InMemory when
/// <c>Testing:UseInMemoryDatabase=true</c> (E2E only), PostgreSQL (Npgsql) otherwise.
/// Each context gets its own InMemory database name and its own migrations history table in
/// its own schema — without that the two would fight over a single history table, and each
/// startup would see the other's migrations as unknown.
/// </summary>
internal static class BallastProviderSelection
{
    private const string InMemoryDatabaseName = "ballast";
    private const string DefaultConnectionString = "Host=localhost;Port=5432;Database=ballast;Username=postgres;Password=postgres";

    /// <summary>
    /// EF Core's default migrations history table name, written as a literal on purpose:
    /// <c>HistoryRepository.DefaultTableName</c> does not exist in EF Core 10.0.6 (verified
    /// against the assembly). Do not swap it for a framework constant without confirming one exists.
    /// </summary>
    internal const string MigrationsHistoryTableName = "__EFMigrationsHistory";

    internal static bool UseInMemory(IConfiguration configuration) =>
        string.Equals(configuration["Testing:UseInMemoryDatabase"], "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Environment.GetEnvironmentVariable("Testing__UseInMemoryDatabase"), "true", StringComparison.OrdinalIgnoreCase);

    internal static string ConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString("Default") ?? DefaultConnectionString;

    internal static void Configure(
        DbContextOptionsBuilder options,
        IConfiguration configuration,
        string inMemorySuffix,
        string migrationsHistorySchema)
    {
        if (UseInMemory(configuration))
        {
            // E2E only: unique per context AND per factory, so neither the two contexts nor
            // parallel test classes ever share an InMemory store.
            var dbName = configuration["Testing:InMemoryDatabaseName"] ?? InMemoryDatabaseName;
            options.UseInMemoryDatabase($"{dbName}-{inMemorySuffix}");
            return;
        }

        options.UseNpgsql(ConnectionString(configuration), npgsql =>
        {
            npgsql.MigrationsAssembly(typeof(BallastProviderSelection).Assembly.GetName().Name!);
            npgsql.MigrationsHistoryTable(MigrationsHistoryTableName, migrationsHistorySchema);
        });
    }
}
