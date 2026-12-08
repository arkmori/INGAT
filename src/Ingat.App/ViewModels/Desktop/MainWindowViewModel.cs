using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.ViewModels.Desktop;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly WindowManagerService _windows;
    private readonly DesktopAppLauncher _launcher;
    private string _clockText;
    private bool _isProgramsMenuOpen;
    private bool _isNoteVisible = true;
    private bool _isBusy;

    public MainWindowViewModel(WindowManagerService windows, DesktopAppLauncher launcher)
    {
        _windows = windows;
        _launcher = launcher;
        _clockText = DateTime.Now.ToString("HH:mm");

        Icons = new ObservableCollection<DesktopIconViewModel>(
            DesktopApps.All.Select(d => new DesktopIconViewModel(d, SelectIcon, OpenApp)));

        ToggleProgramsMenuCommand = new RelayCommand(() => IsProgramsMenuOpen = !IsProgramsMenuOpen);
        DismissNoteCommand = new RelayCommand(() => IsNoteVisible = false);
        EscapeCommand = new RelayCommand(Escape);

        // Like the reference: a "Read me first" window sits behind the start window.
        _launcher.Launch(DesktopApp.ReadMe);
        _launcher.Launch(DesktopApp.Start);
    }

    public ObservableCollection<DesktopIconViewModel> Icons { get; }
    public ObservableCollection<DesktopWindowViewModel> Windows => _windows.Windows;

    public string ClockText { get => _clockText; private set => SetProperty(ref _clockText, value); }
    public bool IsProgramsMenuOpen { get => _isProgramsMenuOpen; private set => SetProperty(ref _isProgramsMenuOpen, value); }
    public bool IsNoteVisible { get => _isNoteVisible; private set => SetProperty(ref _isNoteVisible, value); }

    /// <summary>When true the whole desktop shows the Busy cursor (used later for database/CSV work).</summary>
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

    public string NoteText =>
        "Double-click an icon to open it. Esc closes the active window. Everything in here is fictional.";

    public ICommand ToggleProgramsMenuCommand { get; }
    public ICommand DismissNoteCommand { get; }
    public ICommand EscapeCommand { get; }

    public void Tick() => ClockText = DateTime.Now.ToString("HH:mm");

    /// <summary>Called when the empty desktop is clicked.</summary>
    public void ClickDesktop()
    {
        foreach (var icon in Icons) icon.IsSelected = false;
        IsProgramsMenuOpen = false;
    }

    private void SelectIcon(DesktopIconViewModel selected)
    {
        IsProgramsMenuOpen = false;
        foreach (var icon in Icons) icon.IsSelected = ReferenceEquals(icon, selected);
    }

    private void OpenApp(DesktopApp app)
    {
        IsProgramsMenuOpen = false;
        _launcher.Launch(app);
    }

    private void Escape()
    {
        if (IsProgramsMenuOpen) IsProgramsMenuOpen = false;
        else _windows.CloseActive();
    }
}
