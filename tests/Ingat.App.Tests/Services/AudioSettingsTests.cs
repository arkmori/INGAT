using Ingat.App.Services;
using Xunit;

namespace Ingat.App.Tests.Services;

public class AudioSettingsTests
{
    [Fact]
    public void DefaultVolume_Is40Percent_AndNotMuted()
    {
        var audio = new AudioSettings();

        Assert.Equal(40, audio.VolumePercent);
        Assert.False(audio.IsMuted);
        Assert.Equal(0.4f, audio.EffectiveVolume, 3);
    }

    [Fact]
    public void Volume_IsKeptBetween0And100()
    {
        var audio = new AudioSettings();

        audio.VolumePercent = 250;
        Assert.Equal(100, audio.VolumePercent);

        audio.VolumePercent = -5;
        Assert.Equal(0, audio.VolumePercent);
    }

    [Fact]
    public void Muting_SilencesTheMusic_AndUnmutingBringsTheVolumeBack()
    {
        var audio = new AudioSettings { VolumePercent = 70 };

        audio.IsMuted = true;
        Assert.Equal(0f, audio.EffectiveVolume);
        Assert.Equal(70, audio.VolumePercent); // the slider position is not lost

        audio.IsMuted = false;
        Assert.Equal(0.7f, audio.EffectiveVolume, 3);
    }

    [Fact]
    public void ChangingTheVolume_RaisesPropertyChanged()
    {
        var audio = new AudioSettings();
        var changed = new List<string?>();
        audio.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        audio.VolumePercent = 10;

        Assert.Contains(nameof(AudioSettings.EffectiveVolume), changed);
    }
}
