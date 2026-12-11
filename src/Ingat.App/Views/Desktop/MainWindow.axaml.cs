using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ingat.App.Cursors;
using Ingat.App.Services;
using Ingat.App.ViewModels.Dialogue;
using Ingat.App.ViewModels.Desktop;

namespace Ingat.App.Views.Desktop;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

    // Total length of the black fade between the opening picture and the desktop (fade out + fade in)
    private const double FadeSeconds = 2.5;

    // Played one after another, forever, once the dialogue is over
    private static readonly string[] MusicFiles =
    {
        "bombinsound-retro-funky-groove-lightwight-funk-622862.mp3",
    };

    // Loops on the title screen until CLOCK IN
    private static readonly string[] TitleMusicFiles =
    {
        "osynthw-retro-chill-screen-372755.mp3",
    };

    private static IEnumerable<string> AudioPaths(IEnumerable<string> files) =>
        files.Select(f => System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", f));

    private DialogueViewModel? _dialogue;
    private MusicPlayer? _music;
    private DisplaySettings? _display;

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

    // ---------- Opening picture -> Mane-san's dialogue -> desktop ----------
    /// <summary>Hooks up the opening scene. Without it, CLOCK IN goes straight to the desktop.</summary>
    public void ConfigureIntro(DialogueViewModel dialogue, MusicPlayer music, AudioSettings audio, DisplaySettings display)
    {
        _display = display;
        display.IsFullScreen = WindowState == WindowState.FullScreen;
        display.PropertyChanged += (_, _) => WindowState = display.IsFullScreen ? WindowState.FullScreen : WindowState.Normal;
        StartupScreen.ConfigureSettings(audio, display);
        _dialogue = dialogue;
        _music = music;
        DialogueScreen.DataContext = dialogue;
        dialogue.Finished += OnDialogueFinished;
        Closed += (_, _) => music.Dispose();
        Opened += (_, _) => music.PlayPlaylist(AudioPaths(TitleMusicFiles)); // title screen music
    }

    // F11 switches between full screen and a normal window
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.F11) return;
        if (_display is not null) _display.IsFullScreen = !_display.IsFullScreen;
        else WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
        e.Handled = true;
    }

    // Keeps the Settings switch in step when the window state changes some other way
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && _display is not null)
            _display.IsFullScreen = WindowState == WindowState.FullScreen;
    }

    // Start menu -> Power off
    private void OnPowerOff(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Close();

    // The dialogue is over (read to the end or skipped): the dark layer goes away, the desktop becomes usable
    // and the music starts
    private void OnDialogueFinished()
    {
        DialogueScreen.IsVisible = false;
        _music?.PlayPlaylist(AudioPaths(MusicFiles));
    }

    private void OnClockedIn(object? sender, EventArgs e) => _ = PlayClockInTransitionAsync();

    private async Task PlayClockInTransitionAsync()
    {
        var half = TimeSpan.FromSeconds(FadeSeconds / 2);

        _music?.Stop(); // title music ends here; the game music starts after the dialogue

        await FadeAsync(0, 1, half);            // picture fades to black
        StartupScreen.IsVisible = false;           // swap while the screen is fully black
        DesktopRoot.IsVisible = true;           // the desktop is shown (dimmed while Mane-san talks)
        if (_dialogue is not null)
        {
            _dialogue.Begin();
            DialogueScreen.IsVisible = true;
        }
        await FadeAsync(1, 0, half);            // fades in from black
    }

    private async Task FadeAsync(double from, double to, TimeSpan duration)
    {
        var clock = Stopwatch.StartNew();
        var done = new TaskCompletionSource();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };

        timer.Tick += (_, _) =>
        {
            double t = Math.Min(1, clock.Elapsed / duration);
            FadeCover.Opacity = from + (to - from) * t;
            if (t < 1) return;
            timer.Stop();
            done.TrySetResult();
        };

        timer.Start();
        await done.Task;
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
