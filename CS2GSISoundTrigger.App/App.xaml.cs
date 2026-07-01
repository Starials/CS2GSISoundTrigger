using System.IO;
using System.Text.Json;
using System.Windows;
using CS2GSISoundTrigger.App.ViewModels;
using CS2GSISoundTrigger.Core;
using CS2GSISoundTrigger.Core.Config;
using CS2GSISoundTrigger.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CS2GSISoundTrigger.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Load settings
        var settings = LoadSettings();

        // Build DI container
        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddDebug();
        });

        services.AddCoreServices(settings);

        // Register ViewModels
        services.AddTransient<MainViewModel>();
        services.AddTransient<SettingsViewModel>();

        Services = services.BuildServiceProvider();

        // Create and show main window
        var mainViewModel = Services.GetRequiredService<MainViewModel>();
        var mainWindow = new MainWindow { DataContext = mainViewModel };
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Save mappings and settings before exit
        try
        {
            var mappingService = Services.GetService<IMappingService>();
            mappingService?.Save();
        }
        catch { }

        // Stop GSI listener on exit
        var gsiService = Services.GetService<IGsiService>();
        gsiService?.Dispose();

        base.OnExit(e);
    }

    private static AppSettings LoadSettings()
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        try
        {
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json,
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
                if (settings != null)
                    return settings;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load appsettings.json: {ex.Message}");
        }

        // Return defaults if file doesn't exist or fails to parse
        return new AppSettings();
    }
}
