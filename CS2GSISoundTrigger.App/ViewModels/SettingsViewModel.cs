using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using CS2GSISoundTrigger.Core.Config;
using CS2GSISoundTrigger.Core.Services;

namespace CS2GSISoundTrigger.App.ViewModels;

public class SettingsViewModel : INotifyPropertyChanged
{
    private readonly AppSettings _settings;
    private readonly ISoundService _soundService;

    public int GsiPort
    {
        get => _settings.GsiPort;
        set { _settings.GsiPort = value; OnPropertyChanged(); }
    }

    public float MasterVolume
    {
        get => _settings.MasterVolume;
        set
        {
            _settings.MasterVolume = value;
            _soundService.SetMasterVolume(value);
            OnPropertyChanged();
        }
    }

    public bool MinimizeToTray
    {
        get => _settings.MinimizeToTray;
        set { _settings.MinimizeToTray = value; OnPropertyChanged(); }
    }

    public bool AutoStartListening
    {
        get => _settings.AutoStartListening;
        set { _settings.AutoStartListening = value; OnPropertyChanged(); }
    }

    public string ToggleShortcut
    {
        get => _settings.ToggleShortcut;
        set
        {
            _settings.ToggleShortcut = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShortcutValid));
        }
    }

    public bool ShortcutValid => IsValidShortcut(ToggleShortcut);

    public static bool IsValidShortcut(string shortcut)
    {
        if (string.IsNullOrWhiteSpace(shortcut)) return false;
        try
        {
            var converter = new System.Windows.Input.KeyGestureConverter();
            converter.ConvertFromString(shortcut);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public SettingsViewModel(AppSettings settings, ISoundService soundService)
    {
        _settings = settings;
        _soundService = soundService;
    }

    public void Save()
    {
        var configPath = System.IO.Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(_settings,
                new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                });
            System.IO.File.WriteAllText(configPath, json);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存设置失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
