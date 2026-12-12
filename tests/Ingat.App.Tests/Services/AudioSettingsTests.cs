using Ingat.App.Services;
using Xunit;

namespace Ingat.App.Tests.Services;

public class AudioSettingsTests
{
    [Fact]
    public void Defaults_AreMaster100_Music40_Sfx40_NothingMuted()
    {
        var audio = new AudioSettings();

        Assert.Equal(100, audio.MasterVolumePercent);
        Assert.Equal(40, audio.MusicVolumePercent);
        Assert.Equal(40, audio.SfxVolumePercent);
        Assert.False(audio.IsMusicMuted);
        Assert.False(audio.IsSfxMuted);
        Assert.Equal(0.4f, audio.MusicVolume, 3);
        Assert.Equal(0.4f, audio.SfxVolume, 3);
    }

    [Fact]
    public void Volumes_AreKeptBetween0And100()
    {
        var audio = new AudioSettings();

        audio.MasterVolumePercent = 250;
        audio.MusicVolumePercent = -5;
        audio.SfxVolumePercent = 101;

        Assert.Equal(100, audio.MasterVolumePercent);
        Assert.Equal(0, audio.MusicVolumePercent);
        Assert.Equal(100, audio.SfxVolumePercent);
    }

    [Fact]
    public void MasterVolume_ScalesBothMusicAndSfx()
    {
        var audio = new AudioSettings { MusicVolumePercent = 80, SfxVolumePercent = 50 };

        audio.MasterVolumePercent = 50;

        Assert.Equal(0.4f, audio.MusicVolume, 3);
        Assert.Equal(0.25f, audio.SfxVolume, 3);

        audio.MasterVolumePercent = 0;

        Assert.Equal(0f, audio.MusicVolume);
        Assert.Equal(0f, audio.SfxVolume);
    }

    [Fact]
    public void MutingMusic_DoesNotSilenceTheSfx_AndTheSliderPositionIsKept()
    {
        var audio = new AudioSettings { MusicVolumePercent = 70 };

        audio.IsMusicMuted = true;

        Assert.Equal(0f, audio.MusicVolume);
        Assert.Equal(0.4f, audio.SfxVolume, 3);
        Assert.Equal(70, audio.MusicVolumePercent);

        audio.IsMusicMuted = false;

        Assert.Equal(0.7f, audio.MusicVolume, 3);
    }

    [Fact]
    public void MutingSfx_DoesNotSilenceTheMusic()
    {
        var audio = new AudioSettings();

        audio.IsSfxMuted = true;

        Assert.Equal(0f, audio.SfxVolume);
        Assert.Equal(0.4f, audio.MusicVolume, 3);
    }

    [Fact]
    public void ToggleSound_MutesBothThenUnmutesBoth()
    {
        var audio = new AudioSettings();

        audio.ToggleSound();
        Assert.True(audio.IsMusicMuted);
        Assert.True(audio.IsSfxMuted);
        Assert.False(audio.IsSoundOn);

        audio.ToggleSound();
        Assert.False(audio.IsMusicMuted);
        Assert.False(audio.IsSfxMuted);
        Assert.True(audio.IsSoundOn);
    }

    [Fact]
    public void ChangingAVolume_RaisesPropertyChangedForTheMatchingLevel()
    {
        var audio = new AudioSettings();
        var changed = new List<string?>();
        audio.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        audio.MusicVolumePercent = 10;
        Assert.Contains(nameof(AudioSettings.MusicVolume), changed);

        changed.Clear();
        audio.SfxVolumePercent = 10;
        Assert.Contains(nameof(AudioSettings.SfxVolume), changed);

        changed.Clear();
        audio.MasterVolumePercent = 10;
        Assert.Contains(nameof(AudioSettings.MusicVolume), changed);
        Assert.Contains(nameof(AudioSettings.SfxVolume), changed);
    }
}
