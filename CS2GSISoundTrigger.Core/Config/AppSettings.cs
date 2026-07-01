namespace CS2GSISoundTrigger.Core.Config;

/// <summary>
/// Application settings loaded from appsettings.json.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Port for the GSI HTTP listener. Default: 3333.
    /// </summary>
    public int GsiPort { get; set; } = 3333;

    /// <summary>
    /// URI override for the GSI listener. When set, overrides GsiPort.
    /// Example: "http://127.0.0.1:3333/"
    /// </summary>
    public string? GsiUri { get; set; }

    /// <summary>
    /// Display name for the GSI integration configuration file.
    /// </summary>
    public string GsiIntegrationName { get; set; } = "CS2GSISoundTrigger";

    /// <summary>
    /// Global master volume (0.0 to 1.0).
    /// </summary>
    public float MasterVolume { get; set; } = 1.0f;

    /// <summary>
    /// Path to the event-to-sound mappings JSON file.
    /// </summary>
    public string MappingsFilePath { get; set; } = "mappings.json";

    /// <summary>
    /// Path to the default sounds directory.
    /// </summary>
    public string SoundsDirectory { get; set; } = "sounds";

    /// <summary>
    /// Auto-start GSI listener on application launch.
    /// </summary>
    public bool AutoStartListening { get; set; } = false;

    /// <summary>
    /// Minimize to system tray on close.
    /// </summary>
    public bool MinimizeToTray { get; set; } = true;

    /// <summary>
    /// Keyboard shortcut string for toggle listening (e.g. "Ctrl+Shift+S").
    /// Parsed with KeyGestureConverter.
    /// </summary>
    public string ToggleShortcut { get; set; } = "Ctrl+Shift+F9";
}
