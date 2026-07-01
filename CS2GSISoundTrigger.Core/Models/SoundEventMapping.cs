using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace CS2GSISoundTrigger.Core.Models;

/// <summary>
/// Represents a single mapping from a game event to a sound file.
/// Implements INotifyPropertyChanged for real-time UI updates.
/// </summary>
public class SoundEventMapping : INotifyPropertyChanged
{
    private string _id = Guid.NewGuid().ToString("N")[..8];
    private string _eventName = string.Empty;
    private string _eventDisplayName = string.Empty;
    private string _soundFilePath = string.Empty;
    private float _volume = 1.0f;
    private bool _isEnabled = true;
    private double _cooldownSeconds = 0;
    private DateTime _lastTriggered = DateTime.MinValue;

    public string Id
    {
        get => _id;
        set { _id = value; OnPropertyChanged(); }
    }

    public string EventName
    {
        get => _eventName;
        set { _eventName = value; OnPropertyChanged(); }
    }

    public string EventDisplayName
    {
        get => _eventDisplayName;
        set { _eventDisplayName = value; OnPropertyChanged(); }
    }

    public string SoundFilePath
    {
        get => _soundFilePath;
        set { _soundFilePath = value; OnPropertyChanged(); }
    }

    public float Volume
    {
        get => _volume;
        set { _volume = value; OnPropertyChanged(); }
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set { _isEnabled = value; OnPropertyChanged(); }
    }

    public double CooldownSeconds
    {
        get => _cooldownSeconds;
        set { _cooldownSeconds = value; OnPropertyChanged(); }
    }

    [JsonIgnore]
    public DateTime LastTriggered
    {
        get => _lastTriggered;
        set { _lastTriggered = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
