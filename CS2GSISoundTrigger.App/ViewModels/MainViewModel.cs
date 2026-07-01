using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using CS2GSISoundTrigger.App.Views;
using CS2GSISoundTrigger.Core.Config;
using CS2GSISoundTrigger.Core.Models;
using CS2GSISoundTrigger.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CS2GSISoundTrigger.App.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly IGsiService _gsiService;
    private readonly ISoundService _soundService;
    private readonly IMappingService _mappingService;
    private readonly IExportService _exportService;
    private readonly AppSettings _settings;
    private readonly ILogger<MainViewModel> _logger;

    public ObservableCollection<SoundEventMapping> Mappings { get; } = new();

    private bool _isListening;
    public bool IsListening
    {
        get => _isListening;
        set { _isListening = value; OnPropertyChanged(); OnPropertyChanged(nameof(NotListening)); }
    }
    public bool NotListening => !IsListening;

    private string _statusText = "未启动";
    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    private string _statusColor = "#888888";
    public string StatusColor
    {
        get => _statusColor;
        set { _statusColor = value; OnPropertyChanged(); }
    }

    private string _lastEventText = "—";
    public string LastEventText
    {
        get => _lastEventText;
        set { _lastEventText = value; OnPropertyChanged(); }
    }

    private int _port;
    public int Port
    {
        get => _port;
        set { _port = value; OnPropertyChanged(); }
    }

    private float _masterVolume;
    public float MasterVolume
    {
        get => _masterVolume;
        set { _masterVolume = value; _soundService.SetMasterVolume(value); OnPropertyChanged(); }
    }

    public string ToggleShortcut
    {
        get => _settings.ToggleShortcut;
        set { _settings.ToggleShortcut = value; OnPropertyChanged(); }
    }

    // Kill streak tracking
    private int _killStreakCount;
    public int KillStreakCount
    {
        get => _killStreakCount;
        set { _killStreakCount = value; OnPropertyChanged(); }
    }

    private string _killStreakText = "击杀: 0";
    public string KillStreakText
    {
        get => _killStreakText;
        set { _killStreakText = value; OnPropertyChanged(); }
    }

    // Predefined GSI event list for the ComboBox
    public static List<string> AvailableEvents { get; } = new()
    {
        // Round events
        "RoundStarted", "RoundConcluded", "FreezetimeStarted", "FreezetimeOver",
        // Map/Phase events
        "WarmupStarted", "WarmupOver", "MatchStarted", "Gameover",
        "IntermissionStarted", "IntermissionOver",
        // Pause/Timeout
        "PauseStarted", "PauseOver", "TimeoutStarted", "TimeoutOver",
        // Bomb events
        "BombPlanted", "BombPlanting", "BombDefused", "BombDefusing",
        "BombExploded", "BombDropped", "BombPickedup",
        // Multi-kill events (连杀 1-6)
        "PlayerGotKill_Kill", "PlayerGotKill_Headshot",
        "PlayerGotKill_Kill_1", "PlayerGotKill_Kill_2", "PlayerGotKill_Kill_3",
        "PlayerGotKill_Kill_4", "PlayerGotKill_Kill_5", "PlayerGotKill_Kill_6",
        "PlayerGotKill_Headshot_1", "PlayerGotKill_Headshot_2", "PlayerGotKill_Headshot_3",
        "PlayerGotKill_Headshot_4", "PlayerGotKill_Headshot_5", "PlayerGotKill_Headshot_6",
        // Other player events
        "PlayerDied",
        "PlayerTookDamage", "PlayerHealthChanged",
        "PlayerActiveWeaponChanged", "PlayerWeaponsPickedUp",
        "PlayerMVPsChanged", "PlayerMoneyAmountChanged",
        "PlayerFlashAmountChanged", "PlayerBurningAmountChanged",
        // Team events
        "TeamRoundVictory_2", "TeamRoundVictory_3",
        "TeamRoundLoss_2", "TeamRoundLoss_3",
        "TeamScoreChanged",
        // KillFeed
        "KillFeed_Headshot", "KillFeed_Normal",
    };

    public MainViewModel(
        IGsiService gsiService,
        ISoundService soundService,
        IMappingService mappingService,
        IExportService exportService,
        AppSettings settings,
        ILogger<MainViewModel> logger)
    {
        _gsiService = gsiService;
        _soundService = soundService;
        _mappingService = mappingService;
        _exportService = exportService;
        _settings = settings;
        _logger = logger;

        Port = settings.GsiPort;
        MasterVolume = settings.MasterVolume;

        // Load existing mappings
        _mappingService.Load();
        foreach (var mapping in _mappingService.GetAllMappings())
        {
            Mappings.Add(mapping);
        }

        // Subscribe to GSI events
        _gsiService.OnGameEvent += OnGameEvent;
    }

    private void OnGameEvent(object? sender, string eventName)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            // ---- Kill streak tracking ----
            // Reset on round start, player death, freezetime, or warmup end
            if (eventName is "RoundStarted" or "PlayerDied" or "FreezetimeStarted" or "WarmupOver")
            {
                KillStreakCount = 0;
                KillStreakText = "击杀: 0";
            }

            // Save original name for kill events, then transform to streak level
            string? originalKillEvent = null;
            if (eventName is "PlayerGotKill_Kill" or "PlayerGotKill_Headshot")
            {
                KillStreakCount = Math.Min(KillStreakCount + 1, 6);
                KillStreakText = $"击杀: {KillStreakCount}";
                originalKillEvent = eventName;                    // e.g. "PlayerGotKill_Kill"
                eventName = $"{eventName}_{KillStreakCount}";    // e.g. "PlayerGotKill_Kill_3"
            }
            // ----

            LastEventText = $"{DateTime.Now:HH:mm:ss} — {eventName}";

            // Play streak-level sounds
            PlayMatchingSounds(eventName);

            // Also play generic kill sounds (for any kill, regardless of streak)
            if (originalKillEvent != null)
            {
                PlayMatchingSounds(originalKillEvent);
            }
        });
    }

    private void PlayMatchingSounds(string eventName)
    {
        var mappings = _mappingService.GetMappingsForEvent(eventName);
        foreach (var mapping in mappings)
        {
            if (mapping.CooldownSeconds > 0)
            {
                var elapsed = (DateTime.Now - mapping.LastTriggered).TotalSeconds;
                if (elapsed < mapping.CooldownSeconds)
                    continue;
            }

            mapping.LastTriggered = DateTime.Now;

            _logger.LogInformation("Triggered: {Event} -> {Sound}",
                eventName, Path.GetFileName(mapping.SoundFilePath));

            _soundService.Play(mapping.SoundFilePath, mapping.Volume);
        }
    }

    public void ToggleListening()
    {
        if (IsListening)
        {
            StopListening();
        }
        else
        {
            StartListening();
        }
    }

    public void StartListening()
    {
        try
        {
            var started = _gsiService.Start(Port);
            if (started)
            {
                IsListening = true;
                StatusText = $"正在监听 (端口 {Port})";
                StatusColor = "#2E7D32";
                _logger.LogInformation("GSI listener started");
            }
            else
            {
                MessageBox.Show($"无法在端口 {Port} 上启动 GSI 监听器。\n\n请确保端口未被占用，且应用有足够的权限。",
                    "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"启动 GSI 监听器失败：{ex.Message}",
                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void StopListening()
    {
        _gsiService.Stop();
        IsListening = false;
        StatusText = "未启动";
        StatusColor = "#888888";

        // Reset kill streak
        KillStreakCount = 0;
        KillStreakText = "击杀: 0";
    }

    public void AddMapping()
    {
        var mapping = new SoundEventMapping
        {
            EventName = AvailableEvents.FirstOrDefault() ?? "",
            EventDisplayName = "",
            Volume = 1.0f
        };
        Mappings.Add(mapping);
        _mappingService.AddMapping(mapping);
    }

    public void RemoveMapping(SoundEventMapping mapping)
    {
        Mappings.Remove(mapping);
        _mappingService.RemoveMapping(mapping.Id);
        SaveMappings();
    }

    public void ClearAllMappings()
    {
        if (Mappings.Count == 0)
        {
            MessageBox.Show("当前没有任何映射配置。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"确定要清空全部 {Mappings.Count} 条映射配置吗？\n\n此操作不可撤销！",
            "确认清空", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        Mappings.Clear();
        _mappingService.ClearAll();
        _mappingService.Save();
    }

    public void BrowseSoundFile(SoundEventMapping mapping)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择音效文件",
            Filter = "音频文件 (*.mp3;*.wav)|*.mp3;*.wav|MP3 文件 (*.mp3)|*.mp3|WAV 文件 (*.wav)|*.wav",
            InitialDirectory = _mappingService.SoundsDirectory
        };

        if (dialog.ShowDialog() == true)
        {
            mapping.SoundFilePath = dialog.FileName;
            SaveMappings();
        }
    }

    public void PreviewSound(SoundEventMapping mapping)
    {
        if (!string.IsNullOrWhiteSpace(mapping.SoundFilePath) && File.Exists(mapping.SoundFilePath))
        {
            _soundService.Play(mapping.SoundFilePath, mapping.Volume);
        }
        else
        {
            MessageBox.Show("请先选择一个有效的音效文件。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    public void SaveMappings()
    {
        _mappingService.Save();
    }

    public void GenerateConfigFile()
    {
        var result = _gsiService.GenerateConfigFile(_settings.GsiIntegrationName, Port);

        if (result.Success)
        {
            var message = result.Message;

            if (!string.IsNullOrEmpty(result.Cs2ConfigDirectory) &&
                result.FilePath.StartsWith(result.Cs2ConfigDirectory, StringComparison.OrdinalIgnoreCase))
            {
                // File was written directly to CS2 config dir
                MessageBox.Show(message + "\n\n配置文件已就绪，启动 CS2 后即可生效。",
                    "配置文件生成成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                // File written to fallback location — help user move it
                var hint = !string.IsNullOrEmpty(result.Cs2ConfigDirectory)
                    ? $"\n\n目标目录：\n{result.Cs2ConfigDirectory}"
                    : $"\n\nCS2 配置目录通常位于：\n<Steam>\\steamapps\\common\\Counter-Strike Global Offensive\\game\\csgo\\cfg\\";

                MessageBox.Show(message + hint +
                    $"\n\n文件内容已写入，也可手动创建并用以下内容填充。",
                    "配置文件已生成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        else
        {
            // Complete failure — copy content to clipboard
            Clipboard.SetText(result.Content);
            MessageBox.Show(
                $"无法写入配置文件。\n\n" +
                $"配置内容已复制到剪贴板。您可以手动创建文件：\n" +
                $"gamestate_integration_{_settings.GsiIntegrationName}.cfg\n\n" +
                $"⚠ 注意：文件编码必须为 UTF-8 without BOM！",
                "手动配置说明", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public void OpenSettings()
    {
        var settingsVm = new SettingsViewModel(_settings, _soundService);
        var window = new SettingsWindow { DataContext = settingsVm, Owner = Application.Current.MainWindow };
        if (window.ShowDialog() == true)
        {
            // Apply settings
            Port = _settings.GsiPort;
            MasterVolume = _settings.MasterVolume;
            OnPropertyChanged(nameof(ToggleShortcut));
        }
    }

    public void UpdateMappingVolume(SoundEventMapping mapping)
    {
        SaveMappings();
    }

    public void ExportMappings()
    {
        var allMappings = _mappingService.GetAllMappings();
        if (allMappings.Count == 0)
        {
            MessageBox.Show("当前没有任何映射配置，无法导出。",
                "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "导出音效配置",
            Filter = "ZIP 压缩包 (*.zip)|*.zip",
            DefaultExt = ".zip",
            FileName = $"CS2GSI_SoundConfig_{DateTime.Now:yyyyMMdd_HHmmss}.zip"
        };

        if (dialog.ShowDialog() == true)
        {
            var success = _exportService.ExportToZip(dialog.FileName, allMappings.ToList());
            if (success)
            {
                MessageBox.Show($"配置已成功导出！\n\n" +
                    $"文件路径：\n{dialog.FileName}\n\n" +
                    $"包含 {allMappings.Count} 条映射配置。",
                    "导出成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show($"导出失败，请检查目标路径是否有写入权限。",
                    "导出失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public void ImportMappings()
    {
        var dialog = new OpenFileDialog
        {
            Title = "导入音效配置",
            Filter = "ZIP 压缩包 (*.zip)|*.zip",
            DefaultExt = ".zip"
        };

        if (dialog.ShowDialog() != true)
            return;

        var result = _exportService.ImportFromZip(dialog.FileName, _mappingService.SoundsDirectory);

        if (!result.Success)
        {
            MessageBox.Show(result.Message, "导入失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // Add imported mappings to the collection and service
        if (_exportService is ExportService exportService && exportService.LastImportedMappings != null)
        {
            foreach (var mapping in exportService.LastImportedMappings)
            {
                Mappings.Add(mapping);
                _mappingService.AddMapping(mapping);
            }

            SaveMappings();

            MessageBox.Show(
                $"{result.Message}\n\n配置已立即生效，无需重启应用。",
                "导入成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
