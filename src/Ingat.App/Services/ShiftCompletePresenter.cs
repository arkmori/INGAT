namespace Ingat.App.Services;

/// <summary>
/// The "Shift complete" moment: the background music goes quiet while the main window plays its fade.
/// ViewModels call this; the main window draws the picture.
/// </summary>
public interface IShiftCompletePresenter
{
    /// <summary>Mutes the music while the shift-complete sound plays, then restores it.</summary>
    /// <param name="restoreMusicAfter">Brings the music back by itself once the sound has ended.</param>
    void Show(TimeSpan soundLength, bool restoreMusicAfter = false);

    /// <summary>Brings the music back (the next shift started, or the player logged out).</summary>
    void RestoreMusic();
}

/// <summary>Does nothing. Used by tests and when nothing else is wired up.</summary>
public sealed class NullShiftCompletePresenter : IShiftCompletePresenter
{
    public void Show(TimeSpan soundLength, bool restoreMusicAfter = false) { }
    public void RestoreMusic() { }
}

public sealed class ShiftCompletePresenter : IShiftCompletePresenter
{
    private readonly IMusicControl _music;

    public ShiftCompletePresenter(IMusicControl music) => _music = music;

    /// <summary>
    /// Raised so the main window can play the fade for the sound's duration. The task the handler returns completes
    /// when the picture has faded out.
    /// </summary>
    public event Func<TimeSpan, Task>? ShowRequested;

    public void Show(TimeSpan soundLength, bool restoreMusicAfter = false)
    {
        _music.Suspend();

        // The music stays quiet through the sound and the fade out, and comes back once the picture is gone
        var handler = ShowRequested;
        Task finished = handler is null ? Task.Delay(soundLength) : handler(soundLength);

        if (restoreMusicAfter)
            _ = finished.ContinueWith(_ => _music.Resume(), TaskScheduler.Default);
    }

    public void RestoreMusic() => _music.Resume();
}
