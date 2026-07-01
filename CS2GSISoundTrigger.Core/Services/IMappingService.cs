using CS2GSISoundTrigger.Core.Models;

namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Service interface for managing event-to-sound mappings.
/// </summary>
public interface IMappingService
{
    /// <summary>
    /// Gets all configured mappings.
    /// </summary>
    IReadOnlyList<SoundEventMapping> GetAllMappings();

    /// <summary>
    /// Gets only enabled mappings.
    /// </summary>
    IReadOnlyList<SoundEventMapping> GetEnabledMappings();

    /// <summary>
    /// Gets mappings for a specific event name.
    /// </summary>
    IReadOnlyList<SoundEventMapping> GetMappingsForEvent(string eventName);

    /// <summary>
    /// Adds a new mapping.
    /// </summary>
    void AddMapping(SoundEventMapping mapping);

    /// <summary>
    /// Updates an existing mapping by ID.
    /// </summary>
    void UpdateMapping(SoundEventMapping mapping);

    /// <summary>
    /// Removes a mapping by ID.
    /// </summary>
    void RemoveMapping(string id);

    /// <summary>
    /// Clears all mappings from memory. Call Save() to persist.
    /// </summary>
    void ClearAll();

    /// <summary>
    /// Saves all mappings to the JSON file.
    /// </summary>
    void Save();

    /// <summary>
    /// Loads mappings from the JSON file.
    /// </summary>
    void Load();

    /// <summary>
    /// Gets the directory where sounds are stored.
    /// </summary>
    string SoundsDirectory { get; }

    /// <summary>
    /// Gets the path to the mappings JSON file.
    /// </summary>
    string MappingsFilePath { get; }
}
