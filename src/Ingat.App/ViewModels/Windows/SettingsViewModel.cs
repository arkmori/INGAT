using Ingat.App.Services;

namespace Ingat.App.ViewModels.Windows;

/// <summary>The Settings window: music volume and mute.</summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly AudioSettings _audio;

    public SettingsViewModel(AudioSettings audio) => _audio = audio;

    /// <summary>Volume from 0 to 100 (bound to the slider).</summary>
    public double Volume
    {
        get => _audio.VolumePercent;
        set
        {
            _audio.VolumePercent = (int)Math.Round(value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(VolumeText));
        }
    }

    public string VolumeText => $"{_audio.VolumePercent}%";

    public bool IsMuted
    {
        get => _audio.IsMuted;
        set
        {
            _audio.IsMuted = value;
            OnPropertyChanged();
        }
    }
}
