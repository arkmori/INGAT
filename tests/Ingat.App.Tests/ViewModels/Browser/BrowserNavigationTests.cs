using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Game;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Repositories;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Browser;

public class BrowserNavigationTests
{
    private const string StrongPassword = "Secret123!";

    private sealed record Setup(BrowserViewModel Browser, GameViewModel Game, EmailViewModel Email);

    private static Setup Create()
    {
        var accounts = new AccountService(new InMemoryAccountRepository(), new Pbkdf2PasswordHasher(1000));
        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var game = new GameViewModel(accounts, logistics);
        var email = new EmailViewModel(new NoteService(), new MailboxService(new InMemoryMailTemplates(), logistics, () => 1));
        return new Setup(new BrowserViewModel(game, email, logistics), game, email);
    }

    // Creates an account through the screens and logs in
    private static async Task<MainShellViewModel> LoginAsync(GameViewModel game)
    {
        var login = Assert.IsType<LoginViewModel>(game.CurrentScreen);
        login.CreateAccountCommand.Execute(null);

        var create = Assert.IsType<CreateAccountViewModel>(game.CurrentScreen);
        create.Username = "agent_one";
        create.Password = StrongPassword;
        create.ConfirmPassword = StrongPassword;
        await create.CreateAsync();

        login = Assert.IsType<LoginViewModel>(game.CurrentScreen);
        login.Password = StrongPassword;
        await login.LoginAsync();

        return Assert.IsType<MainShellViewModel>(game.CurrentScreen);
    }

    [Fact]
    public void Startup_BackIsLocked_OnTheFirstView()
    {
        var s = Create();

        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public void SwitchingTabs_UnlocksBack_AndBackReturnsToThePreviousTab()
    {
        var s = Create();

        s.Browser.Tabs[1].SelectCommand.Execute(null);
        Assert.True(s.Browser.BackCommand.CanExecute(null));

        s.Browser.BackCommand.Execute(null);

        Assert.Equal("INGAT", s.Browser.ActiveTab!.Title);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public void Back_ReturnsFromCreateAccountToLogin()
    {
        var s = Create();
        Assert.IsType<LoginViewModel>(s.Game.CurrentScreen).CreateAccountCommand.Execute(null);
        Assert.IsType<CreateAccountViewModel>(s.Game.CurrentScreen);
        Assert.True(s.Browser.BackCommand.CanExecute(null));

        s.Browser.BackCommand.Execute(null);

        Assert.IsType<LoginViewModel>(s.Game.CurrentScreen);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public void Back_RetracesScreensAndTabsInTheOrderTheyWereVisited()
    {
        var s = Create();

        // Create account screen, then the Emails tab, then an open mail
        Assert.IsType<LoginViewModel>(s.Game.CurrentScreen).CreateAccountCommand.Execute(null);
        s.Browser.Tabs[1].SelectCommand.Execute(null);
        s.Email.OpenMessageCommand.Execute(s.Email.Messages[0]);
        Assert.True(s.Email.IsReading);

        s.Browser.BackCommand.Execute(null);
        Assert.False(s.Email.IsReading);
        Assert.Equal("Emails", s.Browser.ActiveTab!.Title);

        s.Browser.BackCommand.Execute(null);
        Assert.Equal("INGAT", s.Browser.ActiveTab!.Title);
        Assert.IsType<CreateAccountViewModel>(s.Game.CurrentScreen);

        s.Browser.BackCommand.Execute(null);
        Assert.IsType<LoginViewModel>(s.Game.CurrentScreen);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public async Task LoggingIn_MakesHomeTheFirstView_SoBackIsLocked()
    {
        var s = Create();

        var shell = await LoginAsync(s.Game);

        Assert.IsType<MainShellViewModel>(s.Game.CurrentScreen);
        Assert.False(s.Browser.BackCommand.CanExecute(null));

        shell.NavItems[1].SelectCommand.Execute(null);
        Assert.True(s.Browser.BackCommand.CanExecute(null));

        s.Browser.BackCommand.Execute(null);
        Assert.True(shell.NavItems[0].IsSelected);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public async Task Back_WalksThroughSidebarPagesInOrder()
    {
        var s = Create();
        var shell = await LoginAsync(s.Game);

        shell.NavItems[1].SelectCommand.Execute(null);
        shell.NavItems[2].SelectCommand.Execute(null);
        shell.NavItems[3].SelectCommand.Execute(null);

        s.Browser.BackCommand.Execute(null);
        Assert.True(shell.NavItems[2].IsSelected);

        s.Browser.BackCommand.Execute(null);
        Assert.True(shell.NavItems[1].IsSelected);

        s.Browser.BackCommand.Execute(null);
        Assert.True(shell.NavItems[0].IsSelected);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public async Task Logout_ClearsTheHistory_SoBackNeverReturnsToTheLoggedInScreen()
    {
        var s = Create();
        var shell = await LoginAsync(s.Game);
        shell.NavItems[1].SelectCommand.Execute(null);

        shell.LogoutCommand.Execute(null);

        Assert.IsType<LoginViewModel>(s.Game.CurrentScreen);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public void ClosingATab_ReturnsToThePreviousTab_AndDropsItsHistory()
    {
        var s = Create();
        s.Browser.OpenInventoryCommand.Execute(null);
        Assert.Equal("Inventory", s.Browser.ActiveTab!.Title);

        s.Browser.Tabs[2].CloseCommand.Execute(null);

        Assert.Equal(2, s.Browser.Tabs.Count);
        Assert.Equal("INGAT", s.Browser.ActiveTab!.Title);
        Assert.False(s.Browser.BackCommand.CanExecute(null));
    }

    [Fact]
    public async Task Refresh_OnTheLoginScreen_ClearsTheFormAndMessages()
    {
        var s = Create();
        var login = Assert.IsType<LoginViewModel>(s.Game.CurrentScreen);
        login.Username = "someone";
        login.Password = "WrongPassword1!";
        await login.LoginAsync();
        Assert.True(login.HasError);

        s.Browser.RefreshCommand.Execute(null);

        Assert.Equal("", login.Username);
        Assert.Equal("", login.Password);
        Assert.False(login.HasError);
    }

    [Fact]
    public void Refresh_OnTheCreateAccountScreen_ClearsEveryField()
    {
        var s = Create();
        Assert.IsType<LoginViewModel>(s.Game.CurrentScreen).CreateAccountCommand.Execute(null);
        var create = Assert.IsType<CreateAccountViewModel>(s.Game.CurrentScreen);
        create.Username = "agent_one";
        create.Password = StrongPassword;
        create.ConfirmPassword = StrongPassword;

        s.Browser.RefreshCommand.Execute(null);

        Assert.Equal("", create.Username);
        Assert.Equal("", create.Password);
        Assert.Equal("", create.ConfirmPassword);
        Assert.IsType<CreateAccountViewModel>(s.Game.CurrentScreen);
    }

    [Fact]
    public async Task Refresh_KeepsThePlayerLoggedIn()
    {
        var s = Create();
        await LoginAsync(s.Game);

        s.Browser.RefreshCommand.Execute(null);

        Assert.IsType<MainShellViewModel>(s.Game.CurrentScreen);
    }

    [Fact]
    public void Refresh_OnTheEmailTab_ClearsTheCopiedMessage()
    {
        var s = Create();
        s.Browser.Tabs[1].SelectCommand.Execute(null);
        s.Email.OpenMessageCommand.Execute(s.Email.Messages[0]);
        s.Email.CopyObjectivesCommand.Execute(null);
        Assert.Equal("Copied to your note.", s.Email.StatusText);

        s.Browser.RefreshCommand.Execute(null);

        Assert.Equal("", s.Email.StatusText);
        Assert.True(s.Email.IsReading);
    }

    [Fact]
    public void Refresh_IsAvailableOnEveryTab()
    {
        var s = Create();
        Assert.True(s.Browser.RefreshCommand.CanExecute(null));

        s.Browser.OpenInventoryCommand.Execute(null);
        Assert.True(s.Browser.RefreshCommand.CanExecute(null));

        s.Browser.Tabs[0].SelectCommand.Execute(null);
        Assert.True(s.Browser.RefreshCommand.CanExecute(null));
    }
}