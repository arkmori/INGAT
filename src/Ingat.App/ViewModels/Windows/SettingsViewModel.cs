using System.Windows.Input;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Windows;

/// <summary>The Settings window: Music, Dimension (full screen or not), Help and About.</summary>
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

    // ---------- Music ----------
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
