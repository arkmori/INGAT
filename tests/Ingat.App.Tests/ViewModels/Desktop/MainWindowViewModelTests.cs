using Ingat.App.Services;
using Ingat.App.Tests.TestDoubles;
using Ingat.App.ViewModels.Desktop;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Desktop;

public class MainWindowViewModelTests
{
    private static MainWindowViewModel Create(InMemoryDesktopLayoutStore? store = null)
    {
        var wm = new WindowManagerService();
        var note = new NoteService();
        return new MainWindowViewModel(wm, new DesktopAppLauncher(wm, note), note,
            store ?? new InMemoryDesktopLayoutStore());
    }

    [Fact]
    public void Startup_ShowsFourIcons_AndOpensNoWindows()
    {
        var vm = Create();

        Assert.Equal(new[] { "PLAY", "Settings", "About", "History" }, vm.Icons.Select(i => i.Title));
        Assert.Empty(vm.Windows);
    }

    [Fact]
    public void Icons_StartInALeftColumn_WhenNothingIsSaved()
    {
        var vm = Create();

        Assert.All(vm.Icons, i => Assert.Equal(10, i.X));
        Assert.Equal(new[] { 10.0, 110.0, 210.0, 310.0 }, vm.Icons.Select(i => i.Y));
    }

    [Fact]
    public void SavedPositions_AreRestoredOnStartup()
    {
        var store = new InMemoryDesktopLayoutStore();
        store.Saved["Play"] = new IconPosition(300, 220);

        var vm = Create(store);

        var play = vm.Icons.First(i => i.Title == "PLAY");
        Assert.Equal(300, play.X);
        Assert.Equal(220, play.Y);
    }

    [Fact]
    public void CompletingAMove_SavesEveryIconPosition()
    {
        var store = new InMemoryDesktopLayoutStore();
        var vm = Create(store);
        var about = vm.Icons.First(i => i.Title == "About");

        about.X = 400;
        about.Y = 150;
        about.CompleteMove();

        Assert.Equal(1, store.SaveCount);
        Assert.Equal(4, store.Saved.Count);
        Assert.Equal(new IconPosition(400, 150), store.Saved["About"]);
    }

    [Fact]
    public void ConstrainIcons_PullsIconsBackInsideTheDesktop()
    {
        var vm = Create();
        var play = vm.Icons.First(i => i.Title == "PLAY");
        play.X = 5000;
        play.Y = 5000;

        vm.ConstrainIcons(1000, 600);

        Assert.Equal(1000 - DesktopIconViewModel.IconWidth, play.X);
        Assert.Equal(600 - DesktopIconViewModel.IconHeight, play.Y);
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
        vm.Icons.First(i => i.Title == "About").OpenCommand.Execute(null);
        vm.ToggleProgramsMenuCommand.Execute(null);
        Assert.True(vm.IsProgramsMenuOpen);

        vm.EscapeCommand.Execute(null);
        Assert.False(vm.IsProgramsMenuOpen);
        Assert.Single(vm.Windows);

        vm.EscapeCommand.Execute(null);
        Assert.Empty(vm.Windows);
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

    [Fact]
    public void OpeningPlayTwice_KeepsASingleBrowserWindow()
    {
        var vm = Create();
        var play = vm.Icons.First(i => i.Title == "PLAY");

        play.OpenCommand.Execute(null);
        play.OpenCommand.Execute(null);

        Assert.Single(vm.Windows);
        Assert.Equal("play", vm.Windows[0].Key);
    }
}