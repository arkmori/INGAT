using NAudio.Wave;

namespace Ingat.App.Services;

/// <summary>Short feedback sounds for the player's actions.</summary>
public interface ISoundEffects
{
    /// <summary>A correct choice (right ticket answer, a mail verdict that scores).</summary>
    void PlayCorrect();

    /// <summary>A wrong choice (wrong ticket answer, a mail verdict that scores nothing).</summary>
    void PlayIncorrect();

    /// <summary>Flagging a record, or logging out in the middle of a shift.</summary>
    void PlayPutDown();

    /// <summary>The shift was ended. Returns how long the sound lasts (zero if nothing is playing).</summary>
    TimeSpan PlayShiftComplete();

    /// <summary>Logging out after the shift was ended.</summary>
    void PlayConfetti();
}

/// <summary>Silent stand-in, used by tests and when nothing else is wired up.</summary>
public sealed class NullSoundEffects : ISoundEffects
{
    public void PlayCorrect() { }
    public void PlayIncorrect() { }
    public void PlayPutDown() { }
    public TimeSpan PlayShiftComplete() => TimeSpan.Zero;
    public void PlayConfetti() { }
}

/// <summary>
/// Plays the sound files in Assets/Audio next to the exe at the SFX volume from <see cref="AudioSettings"/> (silent while the SFX are muted).
/// Like the music player it never throws: a missing file, no sound device or a non-Windows system just means no sound.
/// Sound effects: from khinsider.
/// </summary>
public sealed class SoundEffectPlayer : ISoundEffects
{
    private readonly AudioSettings _settings;

    public SoundEffectPlayer(AudioSettings settings) => _settings = settings;

    public void PlayCorrect() => Play("fnaf_score.mp3");
    public void PlayIncorrect() => Play("fnaf_error.mp3");
    public void PlayPutDown() => Play("put_down.mp3");
    public TimeSpan PlayShiftComplete() => Play("fnaf_shiftcomplete.mp3");
    public void PlayConfetti() => Play("confeti_yey.mp3");

    // Returns how long the sound lasts, or zero when nothing was played
    private TimeSpan Play(string file)
    {
        if (!OperatingSystem.IsWindows()) return TimeSpan.Zero;

        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", file);
            if (!File.Exists(path)) return TimeSpan.Zero;

            var reader = new AudioFileReader(path) { Volume = _settings.SfxVolume };
            var length = reader.TotalTime;

            // Muted: nothing to hear, but the caller still learns how long the sound would have lasted
            if (_settings.SfxVolume <= 0f)
            {
                reader.Dispose();
                return length;
            }

            var output = new WaveOutEvent();
            output.Init(reader);
            output.PlaybackStopped += (_, _) =>
            {
                output.Dispose();
                reader.Dispose();
            };
            output.Play();
            return length;
        }
        catch (Exception)
        {
            // Sound is optional
            return TimeSpan.Zero;
        }
    }
}
