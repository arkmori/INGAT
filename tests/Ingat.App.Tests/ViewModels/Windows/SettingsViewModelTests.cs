using Ingat.App.Services;
using Ingat.App.ViewModels.Windows;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Windows;

public class SettingsViewModelTests
{
    [Fact]
    public void Opens_WithTheCurrentSettings()
    {
        var vm = new SettingsViewModel(new AudioSettings());

        Assert.Equal(40, vm.Volume);
        Assert.Equal("40%", vm.VolumeText);
        Assert.False(vm.IsMuted);
    }

    [Fact]
    public void MovingTheSlider_ChangesTheSharedVolume()
    {
        var audio = new AudioSettings();
        var vm = new SettingsViewModel(audio);

        vm.Volume = 75.4;

        Assert.Equal(75, audio.VolumePercent);
        Assert.Equal("75%", vm.VolumeText);
    }

    [Fact]
    public void Mute_IsSharedWithTheMusicPlayerSettings()
    {
        var audio = new AudioSettings();
        var vm = new SettingsViewModel(audio);

        vm.IsMuted = true;

        Assert.True(audio.IsMuted);
        Assert.Equal(0f, audio.EffectiveVolume);
    }
}
