using System.ComponentModel;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Ingat.App.Services;

/// <summary>
/// Plays a list of tracks one after another, forever, at the volume from <see cref="AudioSettings"/>.
/// Audio problems (no sound device, missing file, not running on Windows) are swallowed on purpose:
/// the game must never crash because of music.
/// </summary>
public sealed class MusicPlayer : IDisposable
{
    private readonly AudioSettings _settings;

    private List<string> _tracks = new();
    private int _index;
    private WaveOutEvent? _output;
    private MediaFoundationReader? _reader;
    private VolumeSampleProvider? _volume;
    private double _pendingFadeInSeconds;

    public MusicPlayer(AudioSettings settings)
    {
        _settings = settings;
        _settings.PropertyChanged += OnSettingsChanged;
    }

    /// <summary>Starts the first track that exists, then moves on to the next one when it ends. The list repeats.</summary>
    /// <param name="fadeInSeconds">If above 0, the first track starts silent and rises to full volume over this time.</param>
    public void PlayPlaylist(IEnumerable<string> paths, double fadeInSeconds = 0)
    {
        Stop();
        if (!OperatingSystem.IsWindows()) return;

        _pendingFadeInSeconds = fadeInSeconds;

        _tracks = paths.Where(File.Exists).ToList();
        _index = 0;
        PlayCurrent();
    }

    public void Stop()
    {
        ReleaseTrack();
        _tracks = new List<string>();
    }

    public void Dispose()
    {
        _settings.PropertyChanged -= OnSettingsChanged;
        Stop();
    }

    private void PlayCurrent()
    {
        ReleaseTrack();
        if (_tracks.Count == 0) return;

        try
        {
            _reader = new MediaFoundationReader(_tracks[_index]);
            ISampleProvider source = _reader.ToSampleProvider();
            if (_pendingFadeInSeconds > 0)
            {
                var fade = new FadeInOutSampleProvider(source, initiallySilent: true);
                fade.BeginFadeIn(_pendingFadeInSeconds * 1000);
                source = fade;
                _pendingFadeInSeconds = 0; // only the first play fades; later loops start at full volume
            }

            _volume = new VolumeSampleProvider(source) { Volume = _settings.EffectiveVolume };

            _output = new WaveOutEvent();
            _output.Init(new SampleToWaveProvider16(_volume));
            _output.PlaybackStopped += OnPlaybackStopped;
            _output.Play();
        }
        catch (Exception)
        {
            Stop();
        }
    }

    // The track ended by itself: play the next one (the first one again after the last)
    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is not null || _tracks.Count == 0)
        {
            Stop();
            return;
        }

        _index = (_index + 1) % _tracks.Count;
        PlayCurrent();
    }

    private void ReleaseTrack()
    {
        if (_output is not null)
        {
            _output.PlaybackStopped -= OnPlaybackStopped; // stopping it ourselves must not start the next track
            try { _output.Stop(); } catch (Exception) { /* nothing to do */ }
            _output.Dispose();
            _output = null;
        }

        _reader?.Dispose();
        _reader = null;
        _volume = null;
    }

    // Volume slider or mute switch changed: apply it to the track that is playing
    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_volume is not null) _volume.Volume = _settings.EffectiveVolume;
    }
}
