using System.Windows.Input;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Windows;

/// <summary>The Settings window: Audio, Dimension (full screen or not), Help and About.</summary>
public sealed class SettingsViewModel : ViewModelBase
{
    public const string Music = "Music";
    public const string Dimension = "Dimension";
    public const string Help = "Help";
    public const string About = "About";

    private readonly AudioSettings _audio;
    private readonly DisplaySettings _display;
    private string _section = Music;

    public SettingsViewModel(AudioSettings audio, DisplaySettings? display = null)
    {
        _audio = audio;
        _display = display ?? new DisplaySettings();
        // The title screen's SOUND switch can change the audio too, so the sliders follow the real settings
        _audio.PropertyChanged += (_, _) => NotifyAudioChanged();
        _display.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsFullScreen));
            OnPropertyChanged(nameof(DisplayModeText));
        };
        SelectSectionCommand = new RelayCommand(p => Section = p as string ?? Music);
    }

    // ---------- Sections ----------
    public string Section
    {
        get => _section;
        private set
        {
            if (!SetProperty(ref _section, value)) return;
            OnPropertyChanged(nameof(IsMusicSection));
            OnPropertyChanged(nameof(IsDimensionSection));
            OnPropertyChanged(nameof(IsHelpSection));
            OnPropertyChanged(nameof(IsAboutSection));
        }
    }

    public bool IsMusicSection => _section == Music;
    public bool IsDimensionSection => _section == Dimension;
    public bool IsHelpSection => _section == Help;
    public bool IsAboutSection => _section == About;

    public ICommand SelectSectionCommand { get; }

    // ---------- Audio ----------
    // The sliders work in whole percents; the music and the SFX sit under the master volume

    /// <summary>Master volume from 0 to 100 (bound to the slider).</summary>
    public double MasterVolume
    {
        get => _audio.MasterVolumePercent;
        set => _audio.MasterVolumePercent = (int)Math.Round(value);
    }

    public string MasterVolumeText => $"{_audio.MasterVolumePercent}%";

    public double MusicVolume
    {
        get => _audio.MusicVolumePercent;
        set => _audio.MusicVolumePercent = (int)Math.Round(value);
    }

    public string MusicVolumeText => $"{_audio.MusicVolumePercent}%";

    public bool IsMusicMuted
    {
        get => _audio.IsMusicMuted;
        set => _audio.IsMusicMuted = value;
    }

    public double SfxVolume
    {
        get => _audio.SfxVolumePercent;
        set => _audio.SfxVolumePercent = (int)Math.Round(value);
    }

    public string SfxVolumeText => $"{_audio.SfxVolumePercent}%";

    public bool IsSfxMuted
    {
        get => _audio.IsSfxMuted;
        set => _audio.IsSfxMuted = value;
    }

    private void NotifyAudioChanged()
    {
        foreach (var name in new[]
        {
            nameof(MasterVolume), nameof(MasterVolumeText),
            nameof(MusicVolume), nameof(MusicVolumeText), nameof(IsMusicMuted),
            nameof(SfxVolume), nameof(SfxVolumeText), nameof(IsSfxMuted)
        })
            OnPropertyChanged(name);
    }

    // ---------- Dimension ----------
    public bool IsFullScreen
    {
        get => _display.IsFullScreen;
        set
        {
            _display.IsFullScreen = value;
            OnPropertyChanged();
        }
    }

    public string DisplayModeText => IsFullScreen ? "Full screen" : "Windowed";

    // ---------- Help / About ----------
    public IReadOnlyList<string> HelpParagraphs => AppInfoText.HowToPlay;
    public IReadOnlyList<string> AboutParagraphs => AppInfoText.About;
}
