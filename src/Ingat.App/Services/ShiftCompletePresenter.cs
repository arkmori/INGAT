namespace Ingat.App.Services;

/// <summary>
/// The "Shift complete" moment: the picture over the whole window and the background music going quiet.
/// ViewModels call this; the main window draws the picture.
/// </summary>
public interface IShiftCompletePresenter
{
    /// <summary>Mutes the music and shows the picture while the shift-complete sound plays, then fades it out.</summary>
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

    /// <summary>Raised so the main window can draw the picture. The argument is how long the sound lasts.</summary>
    public event Action<TimeSpan>? ShowRequested;

    public void Show(TimeSpan soundLength, bool restoreMusicAfter = false)
    {
        _music.Suspend();
        ShowRequested?.Invoke(soundLength);

        if (restoreMusicAfter)
            _ = Task.Delay(soundLength).ContinueWith(_ => _music.Resume(), TaskScheduler.Default);
    }

    public void RestoreMusic() => _music.Resume();
}
