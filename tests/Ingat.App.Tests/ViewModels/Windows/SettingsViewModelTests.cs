using Ingat.App.Services;
using Ingat.App.ViewModels.Windows;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Windows;

public class SettingsViewModelTests
{
    [Fact]
    public void Opens_WithTheCurrentAudioSettings()
    {
        var vm = new SettingsViewModel(new AudioSettings());

        Assert.Equal(100, vm.MasterVolume);
        Assert.Equal("100%", vm.MasterVolumeText);
        Assert.Equal(30, vm.MusicVolume);
        Assert.Equal("30%", vm.MusicVolumeText);
        Assert.Equal(40, vm.SfxVolume);
        Assert.Equal("40%", vm.SfxVolumeText);
        Assert.False(vm.IsMusicMuted);
        Assert.False(vm.IsSfxMuted);
    }

    [Fact]
    public void MovingTheSliders_ChangesTheSharedVolumes()
    {
        var audio = new AudioSettings();
        var vm = new SettingsViewModel(audio);

        vm.MasterVolume = 60.2;
        vm.MusicVolume = 75.4;
        vm.SfxVolume = 20;

        Assert.Equal(60, audio.MasterVolumePercent);
        Assert.Equal(75, audio.MusicVolumePercent);
        Assert.Equal(20, audio.SfxVolumePercent);
        Assert.Equal("60%", vm.MasterVolumeText);
        Assert.Equal("75%", vm.MusicVolumeText);
        Assert.Equal("20%", vm.SfxVolumeText);
    }

    [Fact]
    public void MusicAndSfxMute_AreSeparateAndSharedWithTheGameAudio()
    {
        var audio = new AudioSettings();
        var vm = new SettingsViewModel(audio);

        vm.IsMusicMuted = true;

        Assert.True(audio.IsMusicMuted);
        Assert.False(audio.IsSfxMuted);
        Assert.Equal(0f, audio.MusicVolume);

        vm.IsSfxMuted = true;

        Assert.True(audio.IsSfxMuted);
        Assert.Equal(0f, audio.SfxVolume);
    }

    [Fact]
    public void FollowsChangesMadeElsewhere_LikeTheTitleScreenSoundSwitch()
    {
        var audio = new AudioSettings();
        var vm = new SettingsViewModel(audio);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        audio.ToggleSound();

        Assert.True(vm.IsMusicMuted);
        Assert.True(vm.IsSfxMuted);
        Assert.Contains(nameof(SettingsViewModel.IsMusicMuted), changed);
        Assert.Contains(nameof(SettingsViewModel.IsSfxMuted), changed);
    }
}
