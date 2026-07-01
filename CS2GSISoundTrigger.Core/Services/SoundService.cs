using Microsoft.Extensions.Logging;
using NAudio.Wave;

namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Sound playback service using NAudio 2.x.
/// Supports MP3 and WAV formats with concurrent playback.
/// Uses WaveChannel32 for volume control.
/// </summary>
public class SoundService : ISoundService
{
    private readonly ILogger<SoundService> _logger;
    private float _masterVolume = 1.0f;
    private readonly List<WaveOutEvent> _activePlayers = new();
    private readonly object _lock = new();

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav"
    };

    public SoundService(ILogger<SoundService> logger)
    {
        _logger = logger;
    }

    public void Play(string filePath, float volume = 1.0f)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            _logger.LogWarning("Cannot play: empty file path");
            return;
        }

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Cannot play: file not found: {Path}", filePath);
            return;
        }

        if (!IsSupportedFormat(filePath))
        {
            _logger.LogWarning("Cannot play: unsupported format: {Path}", filePath);
            return;
        }

        try
        {
            var effectiveVolume = Math.Clamp(volume * _masterVolume, 0f, 2f);
            var extension = Path.GetExtension(filePath).ToLowerInvariant();

            // Open the audio file
            WaveStream waveStream = extension == ".mp3"
                ? new Mp3FileReader(filePath)
                : new WaveFileReader(filePath);

            // WaveChannel32 provides volume control
            var volumeStream = new WaveChannel32(waveStream)
            {
                Volume = effectiveVolume,
                PadWithZeroes = false
            };

            var player = new WaveOutEvent();
            player.Init(volumeStream);

            // Clean up when playback completes
            player.PlaybackStopped += (s, e) =>
            {
                lock (_lock)
                {
                    _activePlayers.Remove(player);
                }
                volumeStream.Dispose();
                waveStream.Dispose();
                player.Dispose();
            };

            lock (_lock)
            {
                _activePlayers.Add(player);
            }

            player.Play();

            _logger.LogDebug("Playing sound: {Path} at volume {Volume:P0}",
                Path.GetFileName(filePath), effectiveVolume);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error playing sound: {Path}", filePath);
        }
    }

    public void StopAll()
    {
        lock (_lock)
        {
            foreach (var player in _activePlayers.ToList())
            {
                try
                {
                    player.Stop();
                    player.Dispose();
                }
                catch { /* Ignore disposal errors */ }
            }
            _activePlayers.Clear();
        }
        _logger.LogDebug("All sounds stopped");
    }

    public void SetMasterVolume(float volume)
    {
        _masterVolume = Math.Clamp(volume, 0f, 2f);
        _logger.LogDebug("Master volume set to {Volume:P0}", _masterVolume);
    }

    public bool IsSupportedFormat(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return SupportedExtensions.Contains(ext);
    }
}
