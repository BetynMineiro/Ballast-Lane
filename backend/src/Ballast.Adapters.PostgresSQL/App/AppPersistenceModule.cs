using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ballast.Adapters.PostgresSQL.App;
using Ballast.Adapters.PostgresSQL.App.Storage;
using Ballast.Adapters.PostgresSQL.App.Stores;
using Ballast.Application.Interfaces.Pipeline;
using Ballast.Application.Interfaces.Storage;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Registers <see cref="App.BallastAppDbContext"/> (schema <c>app</c>) and the EF-backed
/// pipeline and storage stores.
/// </summary>
/// <remarks>
/// Root namespace on purpose — see <see cref="IdentityPersistenceModule"/>.
/// </remarks>
public static class AppPersistenceModule
{
    public static IServiceCollection AddBallastAppPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BallastAppDbContext>(options =>
            BallastProviderSelection.Configure(options, configuration, "app", BallastAppDbContext.SchemaName));

        services.AddScoped<IPipelineProjectStore, PipelineProjectStore>();
        services.AddScoped<IPipelineExecutionStore, PipelineExecutionStore>();
        services.AddScoped<IPipelineInputDocumentStore, PipelineInputDocumentStore>();
        services.AddScoped<IPipelineFinalArtifactStore, PipelineFinalArtifactStore>();
        services.AddScoped<IPipelineHtmlPocStore, PipelineHtmlPocStore>();
        services.AddScoped<IStorageService, StorageService>();

        return services;
    }
}
