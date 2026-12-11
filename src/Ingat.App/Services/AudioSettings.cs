using Ingat.App.ViewModels;

namespace Ingat.App.Services;

/// <summary>
/// The game's volumes: one master volume, plus a volume and a mute switch for the music and for the sound effects.
/// The Settings window changes it, the music player and the sound effects follow it.
/// </summary>
public sealed class AudioSettings : ViewModelBase
{
    public const int DefaultMasterVolumePercent = 100;
    public const int DefaultMusicVolumePercent = 40;
    public const int DefaultSfxVolumePercent = 40;

    private int _masterVolumePercent = DefaultMasterVolumePercent;
    private int _musicVolumePercent = DefaultMusicVolumePercent;
    private int _sfxVolumePercent = DefaultSfxVolumePercent;
    private bool _isMusicMuted;
    private bool _isSfxMuted;

    /// <summary>Master volume from 0 to 100. It scales both the music and the sound effects.</summary>
    public int MasterVolumePercent
    {
        get => _masterVolumePercent;
        set
        {
            if (!SetProperty(ref _masterVolumePercent, Math.Clamp(value, 0, 100))) return;
            OnPropertyChanged(nameof(MusicVolume));
            OnPropertyChanged(nameof(SfxVolume));
        }
    }

    /// <summary>Music volume from 0 to 100 (before the master volume is applied).</summary>
    public int MusicVolumePercent
    {
        get => _musicVolumePercent;
        set
        {
            if (SetProperty(ref _musicVolumePercent, Math.Clamp(value, 0, 100)))
                OnPropertyChanged(nameof(MusicVolume));
        }
    }

    public bool IsMusicMuted
    {
        get => _isMusicMuted;
        set
        {
            if (!SetProperty(ref _isMusicMuted, value)) return;
            OnPropertyChanged(nameof(MusicVolume));
            OnPropertyChanged(nameof(IsSoundOn));
        }
    }

    /// <summary>Sound effects volume from 0 to 100 (before the master volume is applied).</summary>
    public int SfxVolumePercent
    {
        get => _sfxVolumePercent;
        set
        {
            if (SetProperty(ref _sfxVolumePercent, Math.Clamp(value, 0, 100)))
                OnPropertyChanged(nameof(SfxVolume));
        }
    }

    public bool IsSfxMuted
    {
        get => _isSfxMuted;
        set
        {
            if (!SetProperty(ref _isSfxMuted, value)) return;
            OnPropertyChanged(nameof(SfxVolume));
            OnPropertyChanged(nameof(IsSoundOn));
        }
    }

    /// <summary>What the music player should use: 0 to 1 (master x music), and 0 while the music is muted.</summary>
    public float MusicVolume => IsMusicMuted ? 0f : MasterVolumePercent / 100f * (MusicVolumePercent / 100f);

    /// <summary>What the sound effects should use: 0 to 1 (master x SFX), and 0 while the SFX are muted.</summary>
    public float SfxVolume => IsSfxMuted ? 0f : MasterVolumePercent / 100f * (SfxVolumePercent / 100f);

    /// <summary>False only when both the music and the sound effects are muted (the title screen's SOUND switch).</summary>
    public bool IsSoundOn => !(IsMusicMuted && IsSfxMuted);

    /// <summary>The SOUND switch: mutes music and sound effects, or unmutes both.</summary>
    public void ToggleSound()
    {
        bool mute = IsSoundOn;
        IsMusicMuted = mute;
        IsSfxMuted = mute;
    }
}
