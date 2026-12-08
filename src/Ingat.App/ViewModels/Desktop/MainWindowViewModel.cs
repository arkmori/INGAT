using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.ViewModels.Desktop;

public sealed class MainWindowViewModel : ViewModelBase
{
    private const double DefaultIconX = 10;
    private const double DefaultIconStartY = 10;
    private const double DefaultIconRowStep = 100;

    private readonly WindowManagerService _windows;
    private readonly DesktopAppLauncher _launcher;
    private readonly NoteService _note;
    private readonly IDesktopLayoutStore _layoutStore;
    private string _clockText;
    private bool _isProgramsMenuOpen;
    private bool _isBusy;

    public MainWindowViewModel(WindowManagerService windows, DesktopAppLauncher launcher, NoteService note,
        IDesktopLayoutStore layoutStore)
    {
        _windows = windows;
        _launcher = launcher;
        _note = note;
        _layoutStore = layoutStore;
        _clockText = DateTime.Now.ToString("HH:mm");

        Icons = new ObservableCollection<DesktopIconViewModel>(
            DesktopApps.All.Select(d => new DesktopIconViewModel(d, SelectIcon, OpenApp, SaveLayout)));
        ApplySavedLayout();

        ToggleProgramsMenuCommand = new RelayCommand(() => IsProgramsMenuOpen = !IsProgramsMenuOpen);
        DismissNoteCommand = new RelayCommand(() => _note.Dismiss());
        EscapeCommand = new RelayCommand(Escape);

        // Forward note changes so the sticky note binding refreshes
        _note.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NoteService.Text)) OnPropertyChanged(nameof(NoteText));
            if (e.PropertyName == nameof(NoteService.IsVisible)) OnPropertyChanged(nameof(IsNoteVisible));
        };
    }

    public ObservableCollection<DesktopIconViewModel> Icons { get; }
    public ObservableCollection<DesktopWindowViewModel> Windows => _windows.Windows;

    public string ClockText { get => _clockText; private set => SetProperty(ref _clockText, value); }
    public bool IsProgramsMenuOpen { get => _isProgramsMenuOpen; private set => SetProperty(ref _isProgramsMenuOpen, value); }

    public bool IsNoteVisible => _note.IsVisible;
    public string NoteText => _note.Text;

    /// <summary>When true the whole desktop shows the Busy cursor (used later for database/CSV work).</summary>
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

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

    /// <summary>Keeps every icon inside the visible desktop area.</summary>
    public void ConstrainIcons(double width, double height)
    {
        double maxX = Math.Max(0, width - DesktopIconViewModel.IconWidth);
        double maxY = Math.Max(0, height - DesktopIconViewModel.IconHeight);

        foreach (var icon in Icons)
        {
            icon.X = Math.Clamp(icon.X, 0, maxX);
            icon.Y = Math.Clamp(icon.Y, 0, maxY);
        }
    }

    // Restores saved positions, or lines icons up in a left column
    private void ApplySavedLayout()
    {
        var saved = _layoutStore.Load();

        for (int i = 0; i < Icons.Count; i++)
        {
            var icon = Icons[i];
            if (saved.TryGetValue(icon.Definition.App.ToString(), out var position)
                && double.IsFinite(position.X) && double.IsFinite(position.Y))
            {
                icon.X = position.X;
                icon.Y = position.Y;
            }
            else
            {
                icon.X = DefaultIconX;
                icon.Y = DefaultIconStartY + i * DefaultIconRowStep;
            }
        }
    }

    private void SaveLayout(DesktopIconViewModel moved)
    {
        _layoutStore.Save(Icons.ToDictionary(i => i.Definition.App.ToString(), i => new IconPosition(i.X, i.Y)));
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