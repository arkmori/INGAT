using Ingat.App.Services;

namespace Ingat.App.Tests.Services;

/// <summary>Remembers which sounds were requested, in order. Nothing is actually played.</summary>
/// <summary>Remembers what the shift-complete presenter was asked to do.</summary>
public sealed class RecordingShiftCompletePresenter : IShiftCompletePresenter
{
    public List<TimeSpan> Shown { get; } = new();
    public int MusicRestored { get; private set; }

    public List<bool> RestoreAfter { get; } = new();

    public void Show(TimeSpan soundLength, bool restoreMusicAfter = false)
    {
        Shown.Add(soundLength);
        RestoreAfter.Add(restoreMusicAfter);
    }
    public void RestoreMusic() => MusicRestored++;
}

public sealed class RecordingSoundEffects : ISoundEffects
{
    public List<string> Played { get; } = new();

    public void PlayCorrect() => Played.Add("correct");
    public void PlayIncorrect() => Played.Add("incorrect");
    public void PlayPutDown() => Played.Add("putdown");
    public TimeSpan ShiftCompleteLength { get; set; } = TimeSpan.FromSeconds(4);

    public TimeSpan PlayShiftComplete()
    {
        Played.Add("shiftcomplete");
        return ShiftCompleteLength;
    }
    public void PlayConfetti() => Played.Add("confetti");
}
