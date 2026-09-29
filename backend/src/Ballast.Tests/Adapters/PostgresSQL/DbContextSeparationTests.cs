using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Ballast.Adapters.PostgresSQL;
using Ballast.Adapters.PostgresSQL.App;
using Ballast.Adapters.PostgresSQL.Identity;

namespace Ballast.Tests.Adapters.PostgresSQL;

/// <summary>
/// Architecture tests for the two DbContexts. They build the model with the Npgsql provider —
/// which does NOT open a connection, it only builds the model — so relational metadata (schema,
/// migrations history table) is available to inspect. The InMemory provider carries none of it.
/// </summary>
public class DbContextSeparationTests
{
    /// <summary>
    /// Builds the options through the PRODUCTION helper, never by repeating its configuration
    /// here. A helper that called <c>MigrationsHistoryTable</c> itself would make
    /// <see cref="EachContext_DeclaresItsOwnMigrationsHistoryTable"/> assert on its own setup —
    /// a tautology that leaves <see cref="BallastProviderSelection"/> unguarded.
    /// An empty configuration takes the Npgsql branch (no <c>Testing:UseInMemoryDatabase</c>) and
    /// falls back to the built-in dev connection string; building the model opens no connection.
    /// </summary>
    private static DbContextOptions<TContext> ProductionOptionsFor<TContext>(string schema)
        where TContext : DbContext
    {
        var builder = new DbContextOptionsBuilder<TContext>();
        BallastProviderSelection.Configure(builder, EmptyConfiguration, schema, schema);

        return builder.Options;
    }

    private static readonly IConfiguration EmptyConfiguration = new ConfigurationBuilder().Build();

    private static BallastAppDbContext CreateAppContext() =>
        new(ProductionOptionsFor<BallastAppDbContext>(BallastAppDbContext.SchemaName));

    private static BallastIdentityDbContext CreateIdentityContext() =>
        new(ProductionOptionsFor<BallastIdentityDbContext>(BallastIdentityDbContext.SchemaName));

    [Fact]
    public void AppContext_HasNoIdentityEntityTypes_SoTheContextsStayIndependent()
    {
        using var db = CreateAppContext();

        var identityTypes = db.Model.GetEntityTypes()
            .Where(t => IsIdentityType(t.ClrType))
            .Select(t => t.ClrType.FullName)
            .ToList();

        Assert.Empty(identityTypes);
    }

    [Fact]
    public void Contexts_ShareNoEntityType()
    {
        using var appDb = CreateAppContext();
        using var identityDb = CreateIdentityContext();

        var appTypes = appDb.Model.GetEntityTypes().Select(t => t.ClrType).ToHashSet();
        var identityTypes = identityDb.Model.GetEntityTypes().Select(t => t.ClrType).ToHashSet();

        Assert.Empty(appTypes.Intersect(identityTypes).Select(t => t.FullName));
    }

    [Fact]
    public void AppContext_MapsEveryEntityToAppSchema()
    {
        using var db = CreateAppContext();

        var wrongSchema = db.Model.GetEntityTypes()
            .Select(t => new { t.ClrType.Name, Schema = t.GetSchema() ?? db.Model.GetDefaultSchema() })
            .Where(x => x.Schema != BallastAppDbContext.SchemaName)
            .Select(x => $"{x.Name} -> {x.Schema}")
            .ToList();

        Assert.Empty(wrongSchema);
    }

    [Fact]
    public void IdentityContext_MapsEveryEntityToIdentitySchema()
    {
        using var db = CreateIdentityContext();

        var wrongSchema = db.Model.GetEntityTypes()
            .Select(t => new { t.ClrType.Name, Schema = t.GetSchema() ?? db.Model.GetDefaultSchema() })
            .Where(x => x.Schema != BallastIdentityDbContext.SchemaName)
            .Select(x => $"{x.Name} -> {x.Schema}")
            .ToList();

        Assert.Empty(wrongSchema);
    }

    [Fact]
    public void ProviderSelection_GivesEachContextItsOwnInMemoryDatabaseName()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Testing:UseInMemoryDatabase"] = "true",
                ["Testing:InMemoryDatabaseName"] = "ballast-test",
            })
            .Build();

        var identityOptions = new DbContextOptionsBuilder<BallastIdentityDbContext>();
        var appOptions = new DbContextOptionsBuilder<BallastAppDbContext>();

        BallastProviderSelection.Configure(identityOptions, configuration, "identity", BallastIdentityDbContext.SchemaName);
        BallastProviderSelection.Configure(appOptions, configuration, "app", BallastAppDbContext.SchemaName);

        var identityName = StoreNameOf(identityOptions.Options);
        var appName = StoreNameOf(appOptions.Options);

        Assert.Equal("ballast-test-identity", identityName);
        Assert.Equal("ballast-test-app", appName);
        Assert.NotEqual(identityName, appName);
    }

    [Fact]
    public void EachContext_DeclaresItsOwnMigrationsHistoryTable()
    {
        using var identityDb = CreateIdentityContext();
        using var appDb = CreateAppContext();

        var identityOptions = RelationalOptionsExtension.Extract(identityDb.GetService<IDbContextOptions>());
        var appOptions = RelationalOptionsExtension.Extract(appDb.GetService<IDbContextOptions>());

        Assert.Equal("identity", identityOptions.MigrationsHistoryTableSchema);
        Assert.Equal("app", appOptions.MigrationsHistoryTableSchema);
        Assert.NotEqual(identityOptions.MigrationsHistoryTableSchema, appOptions.MigrationsHistoryTableSchema);

        Assert.Equal(BallastProviderSelection.MigrationsHistoryTableName, identityOptions.MigrationsHistoryTableName);
        Assert.Equal(BallastProviderSelection.MigrationsHistoryTableName, appOptions.MigrationsHistoryTableName);
    }

    /// <summary>
    /// The InMemory provider's store name is reachable through public API only via the
    /// extension's log fragment (<c>"StoreName=&lt;name&gt; "</c>). Reading
    /// <c>InMemoryOptionsExtension</c> directly would mean depending on an EF internal API
    /// and would raise EF1001.
    /// </summary>
    private static string StoreNameOf(DbContextOptions options)
    {
        var fragment = options.Extensions
            .Select(e => e.Info.LogFragment)
            .Single(f => f.StartsWith("StoreName=", StringComparison.Ordinal));

        return fragment["StoreName=".Length..].Trim();
    }

    private static bool IsIdentityType(Type type) =>
        type.Namespace?.StartsWith("Ballast.Domain.Entities.Identity", StringComparison.Ordinal) == true
        || type.Namespace?.StartsWith("Microsoft.AspNetCore.Identity", StringComparison.Ordinal) == true;
}
