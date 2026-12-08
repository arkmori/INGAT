using Ingat.App.Services;
using Ingat.App.ViewModels.Desktop;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Desktop;

public class MainWindowViewModelTests
{
    private static MainWindowViewModel Create()
    {
        var wm = new WindowManagerService();
        return new MainWindowViewModel(wm, new DesktopAppLauncher(wm));
    }

    [Fact]
    public void Startup_ShowsFiveIcons_AndOpensReadMeBehindStartWindow()
    {
        var vm = Create();

        Assert.Equal(5, vm.Icons.Count);
        Assert.Equal(2, vm.Windows.Count);
        Assert.True(vm.Windows.Single(w => w.Key == "start").IsActive);
    }

    [Fact]
    public void SelectingAnIcon_DeselectsTheOthers_AndClickingDesktopClearsSelection()
    {
        var vm = Create();

        vm.Icons[0].SelectCommand.Execute(null);
        vm.Icons[1].SelectCommand.Execute(null);
        Assert.False(vm.Icons[0].IsSelected);
        Assert.True(vm.Icons[1].IsSelected);

        vm.ClickDesktop();
        Assert.All(vm.Icons, i => Assert.False(i.IsSelected));
    }

    [Fact]
    public void Escape_ClosesProgramsMenuFirst_ThenActiveWindow()
    {
        var vm = Create();
        vm.ToggleProgramsMenuCommand.Execute(null);
        Assert.True(vm.IsProgramsMenuOpen);

        vm.EscapeCommand.Execute(null);
        Assert.False(vm.IsProgramsMenuOpen);
        Assert.Equal(2, vm.Windows.Count);

        vm.EscapeCommand.Execute(null);
        Assert.Single(vm.Windows);
    }

    [Fact]
    public void OpeningAnApp_ClosesProgramsMenu()
    {
        var vm = Create();
        vm.ToggleProgramsMenuCommand.Execute(null);

        vm.Icons.First(i => i.Title == "About").OpenCommand.Execute(null);

        Assert.False(vm.IsProgramsMenuOpen);
        Assert.Contains(vm.Windows, w => w.Key == "about");
    }
}
