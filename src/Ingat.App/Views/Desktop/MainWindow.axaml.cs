using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ingat.App.Cursors;
using Ingat.App.ViewModels.Desktop;

namespace Ingat.App.Views.Desktop;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

    // Sticky note dragging (view plumbing only)
    private bool _noteDragging;
    private Point _noteGrab;
    private Point _noteStartOffset;

    public MainWindow()
    {
        InitializeComponent();

        // View plumbing only: the timer just tells the ViewModel "a second passed".
        _clock.Tick += (_, _) => (DataContext as MainWindowViewModel)?.Tick();
        _clock.Start();
    }

    private void OnDesktopPressed(object? sender, PointerPressedEventArgs e)
    {
        // Only react when the empty desktop itself was clicked, not an icon or window.
        if (ReferenceEquals(e.Source, sender) && DataContext is MainWindowViewModel vm)
            vm.ClickDesktop();
    }

    // Tells the ViewModel the desktop size so icons stay on the grid
    private void OnDesktopSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width <= 0 || e.NewSize.Height <= 0) return;
        if (sender is Control grid) KeepNoteOnDesktop(grid);
        (DataContext as MainWindowViewModel)?.UpdateDesktopSize(e.NewSize.Width, e.NewSize.Height);
    }

    // ---------- Sticky note (drag to move) ----------
    private void OnNotePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border note || note.Parent is not Control desktop) return;
        if (note.RenderTransform is not TranslateTransform move) return;
        if (!e.GetCurrentPoint(note).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null) return; // keep the close button working

        _noteGrab = e.GetPosition(desktop);
        _noteStartOffset = new Point(move.X, move.Y);
        _noteDragging = true;
        note.Cursor = RetroCursors.Move;
        e.Pointer.Capture(note);
        e.Handled = true;
    }

    private void OnNoteMoved(object? sender, PointerEventArgs e)
    {
        if (!_noteDragging || sender is not Border note || note.Parent is not Control desktop) return;
        if (note.RenderTransform is not TranslateTransform move) return;

        var p = e.GetPosition(desktop);
        SetNoteOffset(note, desktop, move,
            _noteStartOffset.X + (p.X - _noteGrab.X),
            _noteStartOffset.Y + (p.Y - _noteGrab.Y));
    }

    private void OnNoteReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_noteDragging) return;
        _noteDragging = false;
        e.Pointer.Capture(null);
        if (sender is Control note) note.Cursor = null; // fall back to inherited cursor
    }

    // Keeps the note fully inside the desktop area
    private static void SetNoteOffset(Border note, Control desktop, TranslateTransform move, double x, double y)
    {
        move.X = Math.Clamp(x, -note.Bounds.X, Math.Max(-note.Bounds.X, desktop.Bounds.Width - note.Bounds.Right));
        move.Y = Math.Clamp(y, -note.Bounds.Y, Math.Max(-note.Bounds.Y, desktop.Bounds.Height - note.Bounds.Bottom));
    }

    private void KeepNoteOnDesktop(Control desktop)
    {
        if (StickyNote.RenderTransform is TranslateTransform move)
            SetNoteOffset(StickyNote, desktop, move, move.X, move.Y);
    }
}
