namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Result of GSI config file generation.
/// </summary>
public class GsiConfigResult
{
    /// <summary>
    /// Whether the operation was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// The full path where the config file was (or should be) written.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// The generated config file content.
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable message describing the result.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// The auto-detected CS2 config directory, if found.
    /// </summary>
    public string? Cs2ConfigDirectory { get; set; }
}

/// <summary>
/// Service interface for GSI event listening.
/// </summary>
public interface IGsiService : IDisposable
{
    /// <summary>
    /// Whether the GSI listener is currently running.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// The current port being listened on.
    /// </summary>
    int Port { get; }

    /// <summary>
    /// Generates the GSI configuration file and writes it to disk.
    /// Returns detailed result with file path info.
    /// </summary>
    /// <param name="integrationName">Name for the integration.</param>
    /// <param name="port">The port to use in the config.</param>
    GsiConfigResult GenerateConfigFile(string integrationName, int port);

    /// <summary>
    /// Starts the GSI HTTP listener.
    /// </summary>
    /// <param name="port">The port to listen on.</param>
    /// <returns>True if started successfully.</returns>
    bool Start(int port);

    /// <summary>
    /// Stops the GSI HTTP listener.
    /// </summary>
    void Stop();

    /// <summary>
    /// Gets the name of the last triggered event.
    /// </summary>
    string LastTriggeredEvent { get; }

    /// <summary>
    /// Gets the timestamp of the last triggered event.
    /// </summary>
    DateTime LastEventTime { get; }

    /// <summary>
    /// Fired when any GSI game event occurs.
    /// </summary>
    event System.EventHandler<string>? OnGameEvent;
}
