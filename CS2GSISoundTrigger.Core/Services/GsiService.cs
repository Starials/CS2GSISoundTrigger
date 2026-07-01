using CounterStrike2GSI;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.Text;

namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// GSI service wrapping CounterStrike2GSI GameStateListener.
/// Provides HTTP listener for CS2 game state data and fires events
/// for known game state changes.
/// VAC-SAFE: GSI is Valve's official API — game sends HTTP POST data out,
/// no memory reading, no DLL injection, no game process modification.
/// </summary>
public class GsiService : IGsiService
{
    private readonly ILogger<GsiService> _logger;
    private GameStateListener? _listener;
    private int _port;

    public bool IsRunning => _listener?.Running ?? false;
    public int Port => _port;
    public string LastTriggeredEvent { get; private set; } = string.Empty;
    public DateTime LastEventTime { get; private set; } = DateTime.MinValue;

    public event System.EventHandler<string>? OnGameEvent;

    public GsiService(ILogger<GsiService> logger)
    {
        _logger = logger;
    }

    public GsiConfigResult GenerateConfigFile(string integrationName, int port)
    {
        var result = new GsiConfigResult();
        var fileName = $"gamestate_integration_{integrationName}.cfg";
        var configContent = BuildConfigContent(port);
        result.Content = configContent;

        // Step 1: Auto-detect CS2 install path from Steam registry
        var cs2CfgDir = DetectCs2ConfigDirectory();
        result.Cs2ConfigDirectory = cs2CfgDir;

        _logger.LogInformation("CS2 config directory detected: {Dir}", cs2CfgDir ?? "not found");

        // Step 2: Try to write directly to CS2 config dir if found
        if (!string.IsNullOrEmpty(cs2CfgDir) && Directory.Exists(cs2CfgDir))
        {
            try
            {
                var targetPath = Path.Combine(cs2CfgDir, fileName);
                // Write as UTF-8 without BOM (required by CS2)
                File.WriteAllText(targetPath, configContent, new UTF8Encoding(false));
                result.Success = true;
                result.FilePath = targetPath;
                result.Message = $"配置文件已生成：\n{targetPath}";
                _logger.LogInformation("GSI config written to CS2 directory: {Path}", targetPath);
                return result;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Access denied writing to CS2 cfg directory, falling back to app directory");
            }
        }

        // Step 3: Fallback — write to application directory and tell user to move it
        try
        {
            var appDir = AppContext.BaseDirectory;
            var fallbackPath = Path.Combine(appDir, fileName);
            File.WriteAllText(fallbackPath, configContent, new UTF8Encoding(false));

            result.Success = true;
            result.FilePath = fallbackPath;
            result.Message = !string.IsNullOrEmpty(cs2CfgDir)
                ? $"文件已生成在应用目录下。\n\n需要手动复制到 CS2 配置目录：\n{cs2CfgDir}\n\n如果目标目录不存在，请手动创建。"
                : $"文件已生成。\n\n请手动复制到 CS2 配置目录：\n<Steam>\\steamapps\\common\\Counter-Strike Global Offensive\\game\\csgo\\cfg\\";

            _logger.LogInformation("GSI config written to fallback path: {Path}", fallbackPath);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"写入配置文件失败：{ex.Message}";
            _logger.LogError(ex, "Failed to write config file");
        }

        return result;
    }

    private bool _eventsSubscribed;

    public bool Start(int port)
    {
        try
        {
            _port = port;

            // If port changed or no listener yet, recreate
            if (_listener != null && _listener.Port != port)
            {
                _listener.Stop();
                _listener.Dispose();
                _listener = null;
                _eventsSubscribed = false;
            }

            // Create listener only once; reuse on subsequent starts
            if (_listener == null)
            {
                _listener = new GameStateListener(_port);
            }

            // Subscribe events only once
            if (!_eventsSubscribed)
            {
                SubscribeToEvents(_listener);
                _eventsSubscribed = true;
            }

            var started = _listener.Start();
            if (started)
                _logger.LogInformation("GSI listener started on port {Port}", _port);
            else
                _logger.LogError("GSI listener failed to start on port {Port}", _port);

            return started;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start GSI listener on port {Port}", port);
            return false;
        }
    }

    public void Stop()
    {
        try
        {
            _listener?.Stop();
            _logger.LogInformation("GSI listener stopped");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping GSI listener");
        }
    }

    public void Dispose()
    {
        if (_listener != null)
        {
            _listener.Stop();
            _listener.Dispose();
            _listener = null;
            _eventsSubscribed = false;
        }
    }

    /// <summary>
    /// Auto-detect CS2 config directory from Steam registry (Windows only).
    /// For CS2: <steam_path>\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg\
    /// </summary>
    private static string? DetectCs2ConfigDirectory()
    {
        if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(
                System.Runtime.InteropServices.OSPlatform.Windows))
            return null;

        try
        {
            // Read Steam install path from Windows registry
            using var steamKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steamPath = steamKey?.GetValue("SteamPath") as string;

            if (!string.IsNullOrEmpty(steamPath))
            {
                var cs2CfgPath = Path.Combine(steamPath, "steamapps", "common",
                    "Counter-Strike Global Offensive", "game", "csgo", "cfg");

                if (Directory.Exists(cs2CfgPath))
                    return cs2CfgPath;

                // CS2 might be installed on a different library
                var libraryFoldersPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(libraryFoldersPath))
                {
                    var foundPath = FindCs2InLibraries(libraryFoldersPath);
                    if (foundPath != null) return foundPath;
                }
            }
        }
        catch
        {
            // Registry access may fail in some environments
        }

        return null;
    }

    /// <summary>
    /// Parse libraryfolders.vdf to find CS2 in alternate Steam libraries.
    /// </summary>
    private static string? FindCs2InLibraries(string vdfPath)
    {
        try
        {
            var content = File.ReadAllText(vdfPath);
            // Extract paths from libraryfolders.vdf format
            // Format: "path"  "D:\\SteamLibrary"
            var pathMatches = System.Text.RegularExpressions.Regex.Matches(content,
                @"""path""\s+""([^""]+)""");
            foreach (System.Text.RegularExpressions.Match match in pathMatches)
            {
                var libPath = match.Groups[1].Value.Replace("\\\\", "\\");
                var cs2CfgPath = Path.Combine(libPath, "steamapps", "common",
                    "Counter-Strike Global Offensive", "game", "csgo", "cfg");
                if (Directory.Exists(cs2CfgPath))
                    return cs2CfgPath;
            }
        }
        catch { /* Parse failure is non-critical */ }

        return null;
    }

    /// <summary>
    /// Build the GSI configuration file content.
    /// </summary>
    private static string BuildConfigContent(int port)
    {
        return $$"""
"CS2GSISoundTrigger"
{
 "uri" "http://localhost:{{port}}/"
 "timeout" "5.0"
 "buffer"  "0.1"
 "throttle" "0.1"
 "heartbeat" "30.0"
 "data"
 {
   "provider"            "1"
   "map"                 "1"
   "round"               "1"
   "player_id"           "1"
   "player_state"        "1"
   "player_weapons"      "1"
   "player_match_stats"  "1"
   "allgrenades"         "1"
   "bomb"                "1"
   "phase_countdowns"    "1"
   "allplayers_id"       "1"
   "allplayers_state"    "1"
   "allplayers_match_stats" "1"
 }
}
""";
    }

    private void SubscribeToEvents(GameStateListener listener)
    {
        // Round events
        listener.RoundStarted += (e) => FireEvent("RoundStarted");
        listener.RoundConcluded += (e) => FireEvent("RoundConcluded");
        listener.FreezetimeStarted += (e) => FireEvent("FreezetimeStarted");
        listener.FreezetimeOver += (e) => FireEvent("FreezetimeOver");

        // Map/Phase events
        listener.WarmupStarted += (e) => FireEvent("WarmupStarted");
        listener.WarmupOver += (e) => FireEvent("WarmupOver");
        listener.MatchStarted += (e) => FireEvent("MatchStarted");
        listener.Gameover += (e) => FireEvent("Gameover");
        listener.IntermissionStarted += (e) => FireEvent("IntermissionStarted");
        listener.IntermissionOver += (e) => FireEvent("IntermissionOver");

        // Pause/Timeout events
        listener.PauseStarted += (e) => FireEvent("PauseStarted");
        listener.PauseOver += (e) => FireEvent("PauseOver");
        listener.TimeoutStarted += (e) => FireEvent("TimeoutStarted");
        listener.TimeoutOver += (e) => FireEvent("TimeoutOver");

        // Bomb events
        listener.BombPlanted += (e) => FireEvent("BombPlanted");
        listener.BombPlanting += (e) => FireEvent("BombPlanting");
        listener.BombDefused += (e) => FireEvent("BombDefused");
        listener.BombDefusing += (e) => FireEvent("BombDefusing");
        listener.BombExploded += (e) => FireEvent("BombExploded");
        listener.BombDropped += (e) => FireEvent("BombDropped");
        listener.BombPickedup += (e) => FireEvent("BombPickedup");

        // Player events
        listener.PlayerGotKill += (e) =>
        {
            if (e is CounterStrike2GSI.EventMessages.PlayerGotKill kill)
                FireEvent(kill.IsHeadshot ? "PlayerGotKill_Headshot" : "PlayerGotKill_Kill");
        };
        listener.PlayerDied += (e) => FireEvent("PlayerDied");
        listener.PlayerTookDamage += (e) => FireEvent("PlayerTookDamage");
        listener.PlayerHealthChanged += (e) => FireEvent("PlayerHealthChanged");
        listener.PlayerActiveWeaponChanged += (e) => FireEvent("PlayerActiveWeaponChanged");
        listener.PlayerWeaponsPickedUp += (e) => FireEvent("PlayerWeaponsPickedUp");
        listener.PlayerMVPsChanged += (e) => FireEvent("PlayerMVPsChanged");
        listener.PlayerMoneyAmountChanged += (e) => FireEvent("PlayerMoneyAmountChanged");
        listener.PlayerFlashAmountChanged += (e) => FireEvent("PlayerFlashAmountChanged");
        listener.PlayerBurningAmountChanged += (e) => FireEvent("PlayerBurningAmountChanged");

        // Team events
        listener.TeamRoundVictory += (e) =>
        {
            if (e is CounterStrike2GSI.EventMessages.TeamRoundVictory victory)
                FireEvent($"TeamRoundVictory_{(int)victory.Team}");
        };
        listener.TeamRoundLoss += (e) =>
        {
            if (e is CounterStrike2GSI.EventMessages.TeamRoundLoss loss)
                FireEvent($"TeamRoundLoss_{(int)loss.Team}");
        };
        listener.TeamScoreChanged += (e) => FireEvent("TeamScoreChanged");

        // KillFeed (spectator)
        listener.KillFeed += (e) =>
        {
            if (e is CounterStrike2GSI.EventMessages.KillFeed kf)
                FireEvent(kf.IsHeadshot ? "KillFeed_Headshot" : "KillFeed_Normal");
        };

        _logger.LogInformation("Subscribed to all GSI game events");
    }

    private void FireEvent(string eventName)
    {
        LastTriggeredEvent = eventName;
        LastEventTime = DateTime.Now;

        _logger.LogDebug("GSI Event: {EventName}", eventName);
        OnGameEvent?.Invoke(this, eventName);
    }
}
