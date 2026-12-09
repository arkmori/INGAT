using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game;

/// <summary>The INGAT tab. Switches between the login, create account and main screens.</summary>
public sealed class GameViewModel : ViewModelBase
{
    private readonly AccountService _accounts;
    private ViewModelBase _currentScreen;

    public GameViewModel(AccountService accounts)
    {
        _accounts = accounts;
        _currentScreen = NewLoginScreen("", "");
    }

    public ViewModelBase CurrentScreen
    {
        get => _currentScreen;
        private set => SetProperty(ref _currentScreen, value);
    }

    private LoginViewModel NewLoginScreen(string username, string infoMessage) =>
        new(_accounts, ShowMain, ShowCreateAccount, username, infoMessage);

    private void ShowLogin(string username = "", string infoMessage = "") =>
        CurrentScreen = NewLoginScreen(username, infoMessage);

    private void ShowCreateAccount() =>
        CurrentScreen = new CreateAccountViewModel(
            _accounts,
            account => ShowLogin(account.Username, "Account created. Log in to continue."),
            () => ShowLogin());

    private void ShowMain(AccountDto account) =>
        CurrentScreen = new MainShellViewModel(account, () => ShowLogin());
}