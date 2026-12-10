using Ingat.App.ViewModels;

namespace Ingat.App.Services;

/// <summary>The music volume and mute switch. The Settings window changes it, the music player follows it.</summary>
public sealed class AudioSettings : ViewModelBase
{
    public const int DefaultVolumePercent = 40;

    private int _volumePercent = DefaultVolumePercent;
    private bool _isMuted;

    /// <summary>Music volume from 0 to 100.</summary>
    public int VolumePercent
    {
        get => _volumePercent;
        set
        {
            if (SetProperty(ref _volumePercent, Math.Clamp(value, 0, 100)))
                OnPropertyChanged(nameof(EffectiveVolume));
        }
    }

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (SetProperty(ref _isMuted, value))
                OnPropertyChanged(nameof(EffectiveVolume));
        }
    }

    /// <summary>What the player should use: 0 to 1, and 0 while muted.</summary>
    public float EffectiveVolume => IsMuted ? 0f : VolumePercent / 100f;
}
