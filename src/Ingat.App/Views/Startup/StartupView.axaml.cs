using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaApplication = Avalonia.Application;
using Ingat.App.Services;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.Views.Startup;

/// <summary>
/// The title screen. CLOCK IN raises <see cref="ClockedIn"/> (the window does the rest), SETTINGS opens a panel
/// with the audio settings, and SOUND mutes or unmutes everything straight from the bottom bar.
/// </summary>
public partial class StartupView : UserControl
{
    private bool _clicked;
    private AudioSettings? _audio;

    public StartupView()
    {
        InitializeComponent();
    }

    public event EventHandler? ClockedIn;

    /// <summary>Shares the game's audio settings with the title screen so the panel changes the real volume.</summary>
    public void ConfigureSettings(AudioSettings audio, DisplaySettings display)
    {
        if (_audio is not null) _audio.PropertyChanged -= OnAudioChanged;
        _audio = audio;
        _audio.PropertyChanged += OnAudioChanged;
        SettingsPanel.DataContext = new SettingsViewModel(audio, display);
        RefreshSoundLabel();
    }

    /// <summary>Back to the first state (used by Power off): CLOCK IN works again and the settings panel is closed.</summary>
    public void Reset()
    {
        _clicked = false;
        SettingsOverlay.IsVisible = false;
    }

    private void OnAudioChanged(object? sender, PropertyChangedEventArgs e) => RefreshSoundLabel();

    private void RefreshSoundLabel() =>
        SoundLabel.Text = _audio is { IsSoundOn: false } ? "SOUND: OFF" : "SOUND: ON";

    private void OnClockInClick(object? sender, RoutedEventArgs e)
    {
        if (_clicked) return; // ignore extra clicks while the transition plays
        _clicked = true;
        SettingsOverlay.IsVisible = false;
        ClockedIn?.Invoke(this, EventArgs.Empty);
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        if (_clicked) return;
        SettingsOverlay.IsVisible = true;
    }

    private void OnSettingsClose(object? sender, RoutedEventArgs e) => SettingsOverlay.IsVisible = false;

    private void OnExitClick(object? sender, RoutedEventArgs e)
    {
        if (AvaloniaApplication.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    private void OnSoundClick(object? sender, RoutedEventArgs e)
    {
        _audio?.ToggleSound();
    }

    // Clicking the dimmed area outside the panel closes it; clicks on the panel itself do not
    private void OnOverlayPressed(object? sender, PointerPressedEventArgs e) => SettingsOverlay.IsVisible = false;

    private void OnPanelPressed(object? sender, PointerPressedEventArgs e) => e.Handled = true;
}
