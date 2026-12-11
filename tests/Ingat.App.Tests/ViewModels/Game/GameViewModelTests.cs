using Ingat.App.ViewModels.Game;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Repositories;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Game;

public class GameViewModelTests
{
    private const string StrongPassword = "Secret123!";

    private static GameViewModel Create() =>
        new(new AccountService(new InMemoryAccountRepository(), new Pbkdf2PasswordHasher(1000)),
            new LogisticsRunService(new InMemoryLogisticsSeed()));

    // Creates the account through the screens and returns to the login screen
    private static async Task<LoginViewModel> RegisterAsync(GameViewModel game, string username, string password)
    {
        var login = Assert.IsType<LoginViewModel>(game.CurrentScreen);
        login.CreateAccountCommand.Execute(null);

        var create = Assert.IsType<CreateAccountViewModel>(game.CurrentScreen);
        create.Username = username;
        create.Password = password;
        create.ConfirmPassword = password;
        await create.CreateAsync();

        return Assert.IsType<LoginViewModel>(game.CurrentScreen);
    }

    private static async Task<MainShellViewModel> RegisterAndLoginAsync(GameViewModel game)
    {
        var login = await RegisterAsync(game, "agent_one", StrongPassword);
        login.Password = StrongPassword;
        await login.LoginAsync();
        return Assert.IsType<MainShellViewModel>(game.CurrentScreen);
    }

    [Fact]
    public void Startup_ShowsTheLoginScreen()
    {
        var game = Create();

        var login = Assert.IsType<LoginViewModel>(game.CurrentScreen);
        Assert.Equal("", login.Username);
        Assert.False(login.HasError);
    }

    [Fact]
    public async Task CreatingAnAccount_ReturnsToLogin_WithTheUserNameFilledIn()
    {
        var game = Create();

        var login = await RegisterAsync(game, "agent_one", StrongPassword);

        Assert.Equal("agent_one", login.Username);
        Assert.True(login.HasInfo);
        Assert.Equal("", login.Password);
    }

    [Fact]
    public async Task CreatingAnAccount_WithMismatchedPasswords_ShowsAnError_AndStays()
    {
        var game = Create();
        Assert.IsType<LoginViewModel>(game.CurrentScreen).CreateAccountCommand.Execute(null);
        var create = Assert.IsType<CreateAccountViewModel>(game.CurrentScreen);

        create.Username = "agent_one";
        create.Password = StrongPassword;
        create.ConfirmPassword = "Different123!";
        await create.CreateAsync();

        Assert.Same(create, game.CurrentScreen);
        Assert.True(create.HasError);
        Assert.Equal("", create.Password);
    }

    [Fact]
    public async Task CreatingAnAccount_WithAWeakPassword_ShowsWhatIsMissing_AndStays()
    {
        var game = Create();
        Assert.IsType<LoginViewModel>(game.CurrentScreen).CreateAccountCommand.Execute(null);
        var create = Assert.IsType<CreateAccountViewModel>(game.CurrentScreen);

        create.Username = "agent_one";
        create.Password = "password";
        create.ConfirmPassword = "password";
        await create.CreateAsync();

        Assert.Same(create, game.CurrentScreen);
        Assert.Equal("Password needs an uppercase letter, a number and a special symbol.", create.ErrorMessage);
    }

    [Fact]
    public void CancelingAccountCreation_ReturnsToLogin()
    {
        var game = Create();
        Assert.IsType<LoginViewModel>(game.CurrentScreen).CreateAccountCommand.Execute(null);
        var create = Assert.IsType<CreateAccountViewModel>(game.CurrentScreen);

        create.CancelCommand.Execute(null);

        Assert.IsType<LoginViewModel>(game.CurrentScreen);
    }

    [Fact]
    public async Task LoggingIn_ShowsTheMainScreen_WithHomeSelected()
    {
        var game = Create();

        var shell = await RegisterAndLoginAsync(game);

        Assert.Equal("agent_one", shell.Username);
        Assert.Equal(new[] { "Home", "Tickets", "Orders", "Inventory", "Logs and Reports" }, shell.NavItems.Select(n => n.Title));
        Assert.IsType<HomePageViewModel>(shell.CurrentPage);
        Assert.True(shell.NavItems[0].IsSelected);
    }

    [Fact]
    public async Task LoggingIn_WithAWrongPassword_ShowsAnError_AndStaysOnLogin()
    {
        var game = Create();
        var login = await RegisterAsync(game, "agent_one", StrongPassword);

        login.Password = "WrongPassword1!";
        await login.LoginAsync();

        Assert.Same(login, game.CurrentScreen);
        Assert.True(login.HasError);
        Assert.Equal("", login.Password);
    }

    [Fact]
    public async Task ClickingNavButtons_ChangesThePage_AndTheSelection()
    {
        var game = Create();
        var shell = await RegisterAndLoginAsync(game);

        shell.NavItems[1].SelectCommand.Execute(null);
        Assert.IsType<TicketsPageViewModel>(shell.CurrentPage);
        Assert.False(shell.NavItems[0].IsSelected);
        Assert.True(shell.NavItems[1].IsSelected);

        shell.NavItems[2].SelectCommand.Execute(null);
        Assert.IsType<OrdersPageViewModel>(shell.CurrentPage);

        shell.NavItems[4].SelectCommand.Execute(null);
        Assert.IsType<LogsReportsPageViewModel>(shell.CurrentPage);
    }

    [Fact]
    public async Task Logout_ReturnsToTheLoginScreen()
    {
        var game = Create();
        var shell = await RegisterAndLoginAsync(game);

        shell.LogoutCommand.Execute(null);

        var login = Assert.IsType<LoginViewModel>(game.CurrentScreen);
        Assert.Equal("", login.Password);
    }
}
