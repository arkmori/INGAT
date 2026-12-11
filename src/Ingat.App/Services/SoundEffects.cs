using NAudio.Wave;

namespace Ingat.App.Services;

/// <summary>Short feedback sounds for the player's actions.</summary>
public interface ISoundEffects
{
    void PlayCorrect();
    void PlayIncorrect();
}

/// <summary>Silent stand-in, used by tests and when nothing else is wired up.</summary>
public sealed class NullSoundEffects : ISoundEffects
{
    public void PlayCorrect() { }
    public void PlayIncorrect() { }
}

/// <summary>
/// Plays the sfx_*.wav files next to the exe at the volume from <see cref="AudioSettings"/> (silent while muted).
/// Like the music player it never throws: a missing file, no sound device or a non-Windows system just means no sound.
/// </summary>
public sealed class SoundEffectPlayer : ISoundEffects
{
    private readonly AudioSettings _settings;

    public SoundEffectPlayer(AudioSettings settings) => _settings = settings;

    public void PlayCorrect() => Play("sfx_correct.wav");
    public void PlayIncorrect() => Play("sfx_incorrect.wav");

    private void Play(string file)
    {
        if (!OperatingSystem.IsWindows() || _settings.EffectiveVolume <= 0f) return;

        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", file);
            if (!File.Exists(path)) return;

            var reader = new AudioFileReader(path) { Volume = _settings.EffectiveVolume };
            var output = new WaveOutEvent();
            output.Init(reader);
            output.PlaybackStopped += (_, _) =>
            {
                output.Dispose();
                reader.Dispose();
            };
            output.Play();
        }
        catch (Exception)
        {
            // Sound is optional
        }
    }
}
