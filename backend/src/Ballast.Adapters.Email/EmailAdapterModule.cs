using Microsoft.Extensions.DependencyInjection;
using Ballast.Application.Interfaces.Notifications;

namespace Ballast.Adapters.Email;

public static class EmailAdapterModule
{
    public static IServiceCollection AddEmailAdapter(this IServiceCollection services)
    {
        services.AddScoped<INotificationService, LoggingNotificationService>();
        return services;
    }
}
