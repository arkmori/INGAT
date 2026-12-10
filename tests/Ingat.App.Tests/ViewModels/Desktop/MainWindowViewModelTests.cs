using Ingat.App.Services;
using Ingat.App.Tests.TestDoubles;
using Ingat.App.ViewModels.Desktop;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Repositories;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Desktop;

public class MainWindowViewModelTests
{
    private static MainWindowViewModel Create(InMemoryDesktopLayoutStore? store = null)
    {
        var wm = new WindowManagerService();
        var note = new NoteService();
        var accounts = new AccountService(new InMemoryAccountRepository(), new Pbkdf2PasswordHasher(1000));
        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var mailbox = new MailboxService(new InMemoryMailTemplates(), logistics, () => 1);
        return new MainWindowViewModel(wm, new DesktopAppLauncher(wm, note, accounts, logistics, mailbox), note,
            store ?? new InMemoryDesktopLayoutStore());
    }

    [Fact]
    public void Startup_ShowsFourIcons_AndOpensNoWindows()
    {
        var vm = Create();

        Assert.Equal(new[] { "Browser", "Settings", "About", "History" }, vm.Icons.Select(i => i.Title));
        Assert.Empty(vm.Windows);
    }

    [Fact]
    public void Icons_StartInTheFirstGridColumn_WhenNothingIsSaved()
    {
        var vm = Create();

        Assert.All(vm.Icons, i => Assert.Equal(8, i.X));
        Assert.Equal(new[] { 8.0, 112.0, 216.0, 320.0 }, vm.Icons.Select(i => i.Y));
    }

    [Fact]
    public void SavedPositions_AreRestored_SnappedToTheGrid()
    {
        var store = new InMemoryDesktopLayoutStore();
        store.Saved["Play"] = new IconPosition(300, 220);

        var vm = Create(store);

        var play = vm.Icons.First(i => i.Title == "Browser");
        Assert.Equal(296, play.X);
        Assert.Equal(216, play.Y);
    }

    [Fact]
    public void DroppingBetweenCells_SnapsToTheNearestCell_AndSaves()
    {
        var store = new InMemoryDesktopLayoutStore();
        var vm = Create(store);
        vm.UpdateDesktopSize(1000, 600);
        var about = vm.Icons.First(i => i.Title == "About");

        about.X = 130;
        about.Y = 40;
        about.CompleteMove();

        Assert.Equal(104, about.X);
        Assert.Equal(8, about.Y);
        Assert.Equal(1, store.SaveCount);
        Assert.Equal(4, store.Saved.Count);
        Assert.Equal(new IconPosition(104, 8), store.Saved["About"]);
    }

    [Fact]
    public void DroppingOnAnOccupiedCell_MovesToTheNearestFreeCell()
    {
        var vm = Create();
        vm.UpdateDesktopSize(1000, 600);
        var about = vm.Icons.First(i => i.Title == "About");

        about.X = 10;
        about.Y = 12;
        about.CompleteMove();

        Assert.Equal(104, about.X);
        Assert.Equal(8, about.Y);
    }

    [Fact]
    public void UpdateDesktopSize_PullsIconsBackInsideTheGrid()
    {
        var vm = Create();
        var play = vm.Icons.First(i => i.Title == "Browser");
        play.X = 5000;
        play.Y = 5000;

        vm.UpdateDesktopSize(1000, 600);

        Assert.Equal(872, play.X);
        Assert.Equal(424, play.Y);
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
        var play = vm.Icons.First(i => i.Title == "Browser");

        play.OpenCommand.Execute(null);
        play.OpenCommand.Execute(null);

        Assert.Single(vm.Windows);
        Assert.Equal("play", vm.Windows[0].Key);
        Assert.Equal("Browser", vm.Windows[0].Title);
    }
}