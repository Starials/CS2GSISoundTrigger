using System.Text.Json;
using CS2GSISoundTrigger.Core.Models;
using Microsoft.Extensions.Logging;

namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Manages event-to-sound mappings stored in a JSON file.
/// </summary>
public class MappingService : IMappingService
{
    private readonly ILogger<MappingService> _logger;
    private readonly List<SoundEventMapping> _mappings = new();
    private readonly string _mappingsFilePath;
    private readonly string _soundsDirectory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string SoundsDirectory => _soundsDirectory;
    public string MappingsFilePath => _mappingsFilePath;

    public MappingService(ILogger<MappingService> logger, string mappingsFilePath, string soundsDirectory)
    {
        _logger = logger;
        _mappingsFilePath = ResolvePath(mappingsFilePath);
        _soundsDirectory = ResolvePath(soundsDirectory);

        // Ensure directories exist
        var dir = Path.GetDirectoryName(_mappingsFilePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (!Directory.Exists(_soundsDirectory))
        {
            Directory.CreateDirectory(_soundsDirectory);
        }
    }

    public IReadOnlyList<SoundEventMapping> GetAllMappings() => _mappings.AsReadOnly();

    public IReadOnlyList<SoundEventMapping> GetEnabledMappings() =>
        _mappings.Where(m => m.IsEnabled).ToList().AsReadOnly();

    public IReadOnlyList<SoundEventMapping> GetMappingsForEvent(string eventName) =>
        _mappings.Where(m => m.IsEnabled && m.EventName == eventName).ToList().AsReadOnly();

    public void AddMapping(SoundEventMapping mapping)
    {
        _mappings.Add(mapping);
        _logger.LogInformation("Added mapping: {Event} -> {Sound}", mapping.EventName, Path.GetFileName(mapping.SoundFilePath));
    }

    public void UpdateMapping(SoundEventMapping mapping)
    {
        var existing = _mappings.FirstOrDefault(m => m.Id == mapping.Id);
        if (existing != null)
        {
            var index = _mappings.IndexOf(existing);
            _mappings[index] = mapping;
        }
        else
        {
            _mappings.Add(mapping);
        }
    }

    public void RemoveMapping(string id)
    {
        _mappings.RemoveAll(m => m.Id == id);
    }

    public void ClearAll()
    {
        _mappings.Clear();
        _logger.LogInformation("All mappings cleared");
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_mappings, JsonOptions);
            File.WriteAllText(_mappingsFilePath, json);
            _logger.LogInformation("Saved {Count} mappings to {Path}", _mappings.Count, _mappingsFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save mappings to {Path}", _mappingsFilePath);
        }
    }

    public void Load()
    {
        try
        {
            if (File.Exists(_mappingsFilePath))
            {
                var json = File.ReadAllText(_mappingsFilePath);
                var loaded = JsonSerializer.Deserialize<List<SoundEventMapping>>(json, JsonOptions);
                if (loaded != null)
                {
                    _mappings.Clear();
                    _mappings.AddRange(loaded);
                    _logger.LogInformation("Loaded {Count} mappings from {Path}", _mappings.Count, _mappingsFilePath);
                }
            }
            else
            {
                _logger.LogInformation("No mappings file found at {Path}, starting fresh", _mappingsFilePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load mappings from {Path}", _mappingsFilePath);
        }
    }

    private static string ResolvePath(string path)
    {
        if (Path.IsPathRooted(path))
            return path;

        return Path.Combine(AppContext.BaseDirectory, path);
    }
}
