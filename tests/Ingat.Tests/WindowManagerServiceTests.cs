using Ingat.App.Services;
using Ingat.App.ViewModels;
using Xunit;

namespace Ingat.Tests;

public class WindowManagerServiceTests
{
    private static DesktopWindowViewModel Open(WindowManagerService wm, string key) =>
        wm.Open(key, key, "icon", new TextWindowViewModel(key, Array.Empty<string>()), 400, 300);

    [Fact]
    public void Open_AddsWindow_AndMakesItActive()
    {
        var wm = new WindowManagerService();
        var w = Open(wm, "a");

        Assert.Single(wm.Windows);
        Assert.True(w.IsActive);
        Assert.Same(w, wm.ActiveWindow);
    }

    [Fact]
    public void Open_SameKeyTwice_DoesNotDuplicate_AndRaisesExisting()
    {
        var wm = new WindowManagerService();
        var a = Open(wm, "a");
        var b = Open(wm, "b");
        var again = Open(wm, "a");

        Assert.Equal(2, wm.Windows.Count);
        Assert.Same(a, again);
        Assert.True(a.ZIndex > b.ZIndex);
        Assert.True(a.IsActive);
        Assert.False(b.IsActive);
    }

    [Fact]
    public void Minimize_HidesWindow_AndActivatesNextTopmost()
    {
        var wm = new WindowManagerService();
        var a = Open(wm, "a");
        var b = Open(wm, "b");

        wm.Minimize(b);

        Assert.True(b.IsMinimized);
        Assert.False(b.IsActive);
        Assert.True(a.IsActive);
    }

    [Fact]
    public void TaskbarClick_RestoresMinimized_AndMinimizesActive()
    {
        var wm = new WindowManagerService();
        var a = Open(wm, "a");

        wm.TaskbarClick(a);              // active -> minimize
        Assert.True(a.IsMinimized);

        wm.TaskbarClick(a);              // minimized -> restore + focus
        Assert.False(a.IsMinimized);
        Assert.True(a.IsActive);
    }

    [Fact]
    public void Close_RemovesWindow_AndActivatesRemaining()
    {
        var wm = new WindowManagerService();
        var a = Open(wm, "a");
        var b = Open(wm, "b");

        wm.Close(b);

        Assert.Single(wm.Windows);
        Assert.True(a.IsActive);
    }

    [Fact]
    public void CloseActive_ClosesOnlyTheFrontWindow()
    {
        var wm = new WindowManagerService();
        Open(wm, "a");
        var b = Open(wm, "b");

        wm.CloseActive();

        Assert.DoesNotContain(b, wm.Windows);
        Assert.Single(wm.Windows);
    }
}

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
