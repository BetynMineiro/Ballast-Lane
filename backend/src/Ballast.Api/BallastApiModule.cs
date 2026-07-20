using Microsoft.AspNetCore.Mvc;
using Ballast.Adapters.Email;
using Ballast.Adapters.PostgresSQL;
using Ballast.Adapters.Llm;
using Ballast.Application;
using Ballast.Application.Options;
using Ballast.CrossCutting;
using Ballast.CrossCutting.Filters;
using Ballast.CrossCutting.ModelBinding;

namespace Ballast.Api;

public static class BallastApiModule
{
    public static void ConfigureFilters(this MvcOptions options)
    {
        options.Filters.Add<ValidationErrorsResultFilter>();
        options.Filters.Add(new ProducesAttribute("application/json"));
        options.ModelBinderProviders.Insert(0, new StringToEnumModelBinderProvider());
    }

    extension(IServiceCollection services)
    {
        public void ConfigureBallastApiServicesLayer(IConfiguration configuration, IHostEnvironment environment)
        {
            services.ConfigureLogging();
            services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
            services.AddPipelineApplication();
            services.AddLlmAdapter(configuration);
            services.AddBallastPersistence(configuration);
            services.AddBallastIdentity(configuration);
            services.AddAuthApplication(configuration);
            services.AddEmailAdapter();
        }
    }
}
