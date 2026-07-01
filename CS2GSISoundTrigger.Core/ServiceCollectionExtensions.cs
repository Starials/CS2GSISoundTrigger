using CS2GSISoundTrigger.Core.Config;
using CS2GSISoundTrigger.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CS2GSISoundTrigger.Core;

/// <summary>
/// Extension methods for registering Core services in DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCoreServices(this IServiceCollection services, AppSettings settings)
    {
        // Register settings as singleton
        services.AddSingleton(settings);

        // Register services
        services.AddSingleton<IMappingService>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<MappingService>>();
            return new MappingService(logger, settings.MappingsFilePath, settings.SoundsDirectory);
        });

        services.AddSingleton<ISoundService, SoundService>();
        services.AddSingleton<IGsiService, GsiService>();
        services.AddSingleton<IExportService, ExportService>();

        return services;
    }
}
