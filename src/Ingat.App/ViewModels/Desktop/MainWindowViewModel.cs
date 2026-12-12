using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.ViewModels.Desktop;

public sealed class MainWindowViewModel : ViewModelBase
{
    // Used until the real desktop size is known
    private const int UnboundedCells = 1000;

    private readonly WindowManagerService _windows;
    private readonly DesktopAppLauncher _launcher;
    private readonly NoteService _note;
    private readonly IDesktopLayoutStore _layoutStore;
    private int _columns = UnboundedCells;
    private int _rows = UnboundedCells;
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
            DesktopApps.All.Select(d => new DesktopIconViewModel(d, SelectIcon, OpenApp, DropIcon)));
        ApplySavedLayout();
        ArrangeAll();

        ToggleProgramsMenuCommand = new RelayCommand(() => IsProgramsMenuOpen = !IsProgramsMenuOpen);
        DismissNoteCommand = new RelayCommand(() => _note.Dismiss());
        EscapeCommand = new RelayCommand(Escape);

        // Forward note changes so the sticky note binding refreshes
        _note.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NoteService.Text)) OnPropertyChanged(nameof(NoteText));
            if (e.PropertyName == nameof(NoteService.IsVisible)) OnPropertyChanged(nameof(IsNoteVisible));
            if (e.PropertyName == nameof(NoteService.HasObjectives)) OnPropertyChanged(nameof(HasNoteObjectives));
            if (e.PropertyName == nameof(NoteService.ObjectiveLines)) OnPropertyChanged(nameof(NoteObjectiveLines));
        };
    }

    public ObservableCollection<DesktopIconViewModel> Icons { get; }
    public ObservableCollection<DesktopWindowViewModel> Windows => _windows.Windows;

    public string ClockText { get => _clockText; private set => SetProperty(ref _clockText, value); }
    public bool IsProgramsMenuOpen { get => _isProgramsMenuOpen; private set => SetProperty(ref _isProgramsMenuOpen, value); }

    public bool IsNoteVisible => _note.IsVisible;
    public string NoteText => _note.Text;
    public bool HasNoteObjectives => _note.HasObjectives;
    public IReadOnlyList<NoteObjectiveLine> NoteObjectiveLines => _note.ObjectiveLines;

    /// <summary>When true the whole desktop shows the Busy cursor (used later for database/CSV work).</summary>
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

    public ICommand ToggleProgramsMenuCommand { get; }
    public ICommand DismissNoteCommand { get; }
    public ICommand EscapeCommand { get; }

    /// <summary>Power off: closes the Start menu and every open window.</summary>
    public void ShutDown()
    {
        IsProgramsMenuOpen = false;
        foreach (var window in _windows.Windows.ToList()) _windows.Close(window, forceDispose: true);
        _launcher.ResetBrowserSession();
    }

    public void Tick() => ClockText = DateTime.Now.ToString("HH:mm");

    /// <summary>Called when the empty desktop is clicked.</summary>
    public void ClickDesktop()
    {
        foreach (var icon in Icons) icon.IsSelected = false;
        IsProgramsMenuOpen = false;
    }

    /// <summary>Called when the desktop area resizes. Re-snaps icons so they all fit on the grid.</summary>
    public void UpdateDesktopSize(double width, double height)
    {
        _columns = DesktopGrid.ColumnCount(width);
        _rows = DesktopGrid.RowCount(height);
        _windows.FitToDesktop(width, height);
        ArrangeAll();
    }

    // Restores saved positions, or lines icons up in the first column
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
                icon.X = DesktopGrid.XOf(0);
                icon.Y = DesktopGrid.YOf(i);
            }
        }
    }

    // Snaps every icon to a grid cell, giving each icon its own cell
    private void ArrangeAll()
    {
        var occupied = new HashSet<(int, int)>();
        foreach (var icon in Icons) PlaceIcon(icon, occupied);
    }

    // Called when a drag ends: snap the dropped icon, then save
    private void DropIcon(DesktopIconViewModel moved)
    {
        var occupied = Icons
            .Where(i => !ReferenceEquals(i, moved))
            .Select(i => (DesktopGrid.ColumnOf(i.X), DesktopGrid.RowOf(i.Y)))
            .ToHashSet();

        PlaceIcon(moved, occupied);
        SaveLayout();
    }

    private void PlaceIcon(DesktopIconViewModel icon, HashSet<(int, int)> occupied)
    {
        int column = Math.Min(DesktopGrid.ColumnOf(icon.X), _columns - 1);
        int row = Math.Min(DesktopGrid.RowOf(icon.Y), _rows - 1);

        var cell = FindFreeCell(column, row, occupied);
        occupied.Add(cell);

        icon.X = DesktopGrid.XOf(cell.Column);
        icon.Y = DesktopGrid.YOf(cell.Row);
    }

    // Wanted cell if free, otherwise the nearest free cell inside the grid
    private (int Column, int Row) FindFreeCell(int wantedColumn, int wantedRow, HashSet<(int, int)> occupied)
    {
        for (int radius = 0; radius <= Math.Max(_columns, _rows); radius++)
        {
            (int Column, int Row)? best = null;
            int bestDistance = int.MaxValue;

            for (int dc = -radius; dc <= radius; dc++)
            {
                for (int dr = -radius; dr <= radius; dr++)
                {
                    if (Math.Max(Math.Abs(dc), Math.Abs(dr)) != radius) continue;

                    int column = wantedColumn + dc;
                    int row = wantedRow + dr;
                    if (column < 0 || row < 0 || column >= _columns || row >= _rows) continue;
                    if (occupied.Contains((column, row))) continue;

                    int distance = dc * dc + dr * dr;
                    if (distance < bestDistance)
                    {
                        best = (column, row);
                        bestDistance = distance;
                    }
                }
            }

            if (best is not null) return best.Value;
        }

        return (wantedColumn, wantedRow);
    }

    private void SaveLayout()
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
