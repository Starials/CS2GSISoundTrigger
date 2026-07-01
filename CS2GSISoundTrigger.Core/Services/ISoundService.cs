namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Service interface for sound playback.
/// </summary>
public interface ISoundService
{
    /// <summary>
    /// Play a sound file at the specified volume.
    /// Supports MP3 and WAV formats.
    /// </summary>
    /// <param name="filePath">Absolute path to the sound file.</param>
    /// <param name="volume">Volume level (0.0 to 1.0).</param>
    void Play(string filePath, float volume = 1.0f);

    /// <summary>
    /// Stop all currently playing sounds.
    /// </summary>
    void StopAll();

    /// <summary>
    /// Set the global master volume.
    /// </summary>
    /// <param name="volume">Volume level (0.0 to 1.0).</param>
    void SetMasterVolume(float volume);

    /// <summary>
    /// Check if a file path is a supported audio format.
    /// </summary>
    /// <param name="filePath">File path to check.</param>
    /// <returns>True if supported.</returns>
    bool IsSupportedFormat(string filePath);
}
