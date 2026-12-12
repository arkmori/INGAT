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
using Ingat.App.ViewModels.Tutorial;

namespace Ingat.App.Views.Desktop;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

    // Total length of the black fade between the opening picture and the desktop (fade out + fade in)
    private const double FadeSeconds = 2.5;

    // Title screen fade-ins
    private const double TitleFadeInSeconds = 1;
    private const double TitleMusicFadeInSeconds = 5;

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
    private TutorialViewModel? _tutorial;
    private MusicPlayer? _music;
    private DisplaySettings? _display;

    // Sticky note dragging (view plumbing only)
    private bool _noteDragging;
    private Point _noteGrab;
    private Point _noteStartOffset;

    public MainWindow()
    {
        InitializeComponent();
        FadeCover.Opacity = 1; // start black so the title screen can fade in
        SizeChanged += (_, e) => UpdateUiScale(e.NewSize);

        // View plumbing only: the timer just tells the ViewModel "a second passed".
        _clock.Tick += (_, _) => (DataContext as MainWindowViewModel)?.Tick();
        _clock.Start();
        AddHandler(KeyDownEvent, (_, e) => { if (TutorialScreen.ShouldBlockKey(e)) e.Handled = true; },
            Avalonia.Interactivity.RoutingStrategies.Tunnel);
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
    public void ConfigureIntro(DialogueViewModel dialogue, MusicPlayer music, AudioSettings audio, DisplaySettings display,
        TutorialViewModel? tutorial = null)
    {
        _tutorial = tutorial;
        if (tutorial is not null) TutorialScreen.DataContext = tutorial;
        else TutorialScreen.IsVisible = false;
        _display = display;
        display.IsFullScreen = WindowState == WindowState.FullScreen;
        display.PropertyChanged += (_, _) =>
        {
            if (display.IsFullScreen) WindowState = WindowState.FullScreen;
            else ShowWindowed();
        };
        StartupScreen.ConfigureSettings(audio, display);
        _dialogue = dialogue;
        _music = music;
        DialogueScreen.DataContext = dialogue;
        dialogue.Finished += OnDialogueFinished;
        Closed += (_, _) => music.Dispose();
        // Title screen: the picture fades in from black over 1 s and its music fades in over 5 s
        Opened += (_, _) =>
        {
            music.PlayPlaylist(AudioPaths(TitleMusicFiles), TitleMusicFadeInSeconds);
            _ = FadeAsync(1, 0, TimeSpan.FromSeconds(TitleFadeInSeconds));
        };
    }

    // The desktop is designed for about 1280x760. Bigger windows scale everything up (never below normal size),
    // so windowed and full screen look the same and nothing needs its own size rules.
    private const double DesignWidth = 1280, DesignHeight = 760;
    private const double MinUiScale = 1.0, MaxUiScale = 1.5;

    private void UpdateUiScale(Size size)
    {
        if (size.Width <= 0 || size.Height <= 0) return;
        double scale = Math.Clamp(Math.Min(size.Width / DesignWidth, size.Height / DesignHeight), MinUiScale, MaxUiScale);
        DesktopScaler.LayoutTransform = new ScaleTransform(scale, scale);
    }

    // Leaving full screen: a big window (90% of the screen's usable area), centred
    private void ShowWindowed()
    {
        double width = 1440, height = 900;
        PixelPoint? position = null;

        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is not null)
        {
            double scale = screen.Scaling <= 0 ? 1 : screen.Scaling;
            var area = screen.WorkingArea;
            width = area.Width / scale * 0.9;
            height = area.Height / scale * 0.9;
            position = new PixelPoint(
                area.X + (int)((area.Width - width * scale) / 2),
                area.Y + (int)((area.Height - height * scale) / 2));
        }

        width = Math.Max(MinWidth, width);
        height = Math.Max(MinHeight, height);

        void Apply()
        {
            Width = width;
            Height = height;
            if (position is { } p) Position = p;
        }

        Apply();
        WindowState = WindowState.Normal;
        Dispatcher.UIThread.Post(Apply); // the system restores its old bounds first; set the size again afterwards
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

    // Start menu -> Power off: back to the title screen
    private void OnPowerOff(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => _ = PowerOffAsync();

    private bool _poweringOff;

    private async Task PowerOffAsync()
    {
        if (_poweringOff) return; // ignore extra clicks while the fade plays
        _poweringOff = true;
        var half = TimeSpan.FromSeconds(FadeSeconds / 2);

        _music?.Stop();
        await FadeAsync(0, 1, half);               // desktop fades to black
        (DataContext as MainWindowViewModel)?.ShutDown();
        DialogueScreen.IsVisible = false;
        _tutorial?.Reset();
        DesktopRoot.IsVisible = false;
        StartupScreen.Reset();
        StartupScreen.IsVisible = true;
        _music?.PlayPlaylist(AudioPaths(TitleMusicFiles), TitleMusicFadeInSeconds);
        await FadeAsync(1, 0, TimeSpan.FromSeconds(TitleFadeInSeconds)); // title screen fades in
        _poweringOff = false;
    }

    // The dialogue is over (read to the end or skipped): the dark layer goes away, the desktop becomes usable
    // and the music starts
    private void OnDialogueFinished()
    {
        DialogueScreen.IsVisible = false;
        _music?.PlayPlaylist(AudioPaths(MusicFiles));
        _tutorial?.Begin();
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

    private async Task FadeAsync(double from, double to, TimeSpan duration, Control? target = null)
    {
        target ??= FadeCover;
        var clock = Stopwatch.StartNew();
        var done = new TaskCompletionSource();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };

        timer.Tick += (_, _) =>
        {
            double t = Math.Min(1, clock.Elapsed / duration);
            target.Opacity = from + (to - from) * t;
            if (t < 1) return;
            timer.Stop();
            done.TrySetResult();
        };

        timer.Start();
        await done.Task;
    }

    // ---------- "Shift complete" picture ----------
    private const double ShiftCompleteFadeInSeconds = 1.5;   // fades in while the sound starts
    private const double ShiftCompleteFadeOutSeconds = 3;     // fades out once the sound has ended
    private bool _shiftCompleteShowing;

    /// <summary>Hooks up the "Shift complete" picture. The presenter asks for it when the player logs out after ending a shift.</summary>
    public void ConfigureShiftComplete(ShiftCompletePresenter presenter) =>
        presenter.ShowRequested += soundLength => _ = PlayShiftCompleteAsync(soundLength);

    private async Task PlayShiftCompleteAsync(TimeSpan soundLength)
    {
        if (_shiftCompleteShowing) return;
        _shiftCompleteShowing = true;

        try
        {
            var fadeIn = TimeSpan.FromSeconds(ShiftCompleteFadeInSeconds);
            if (soundLength < fadeIn) soundLength = fadeIn; // no sound (muted file or no device): still show the picture

            var clock = Stopwatch.StartNew();
            ShiftCompleteScreen.Opacity = 0;
            ShiftCompleteScreen.IsVisible = true;

            await FadeAsync(0, 1, fadeIn, ShiftCompleteScreen);

            var remaining = soundLength - clock.Elapsed;       // hold until the sound ends
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining);

            await FadeAsync(1, 0, TimeSpan.FromSeconds(ShiftCompleteFadeOutSeconds), ShiftCompleteScreen);
        }
        finally
        {
            ShiftCompleteScreen.IsVisible = false;
            _shiftCompleteShowing = false;
        }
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
