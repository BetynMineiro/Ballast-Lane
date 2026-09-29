using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ballast.Adapters.PostgresSQL;

/// <summary>
/// Single persistence entry point: composes the two independent contexts. Identity (schema
/// <c>identity</c>) and the application domain (schema <c>app</c>) share the database and the
/// connection string, but share no model, no migrations and no entities.
/// </summary>
public static class BallastPersistenceModule
{
    public static IServiceCollection AddBallastPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBallastIdentityPersistence(configuration);
        services.AddBallastAppPersistence(configuration);

        return services;
    }
}
