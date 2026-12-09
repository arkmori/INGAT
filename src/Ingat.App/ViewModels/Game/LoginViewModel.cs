using System.Windows.Input;
using Ingat.App.ViewModels.Browser;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game;

public sealed class LoginViewModel : ViewModelBase, IRefreshable
{
    private readonly AccountService _accounts;
    private readonly Action<AccountDto> _onLoggedIn;
    private string _username;
    private string _password = "";
    private string _errorMessage = "";
    private string _infoMessage;

    public LoginViewModel(AccountService accounts, Action<AccountDto> onLoggedIn, Action onCreateAccount,
        string username = "", string infoMessage = "")
    {
        _accounts = accounts;
        _onLoggedIn = onLoggedIn;
        _username = username;
        _infoMessage = infoMessage;

        LoginCommand = new AsyncRelayCommand(LoginAsync);
        CreateAccountCommand = new RelayCommand(onCreateAccount);
    }

    public string Username { get => _username; set => SetProperty(ref _username, value ?? string.Empty); }
    public string Password { get => _password; set => SetProperty(ref _password, value ?? string.Empty); }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public string InfoMessage
    {
        get => _infoMessage;
        private set
        {
            if (SetProperty(ref _infoMessage, value)) OnPropertyChanged(nameof(HasInfo));
        }
    }

    public bool HasError => ErrorMessage.Length > 0;
    public bool HasInfo => InfoMessage.Length > 0;

    public ICommand LoginCommand { get; }
    public ICommand CreateAccountCommand { get; }

    // Clears the form and any message, like reloading the page
    public void Refresh()
    {
        Username = "";
        Password = "";
        ErrorMessage = "";
        InfoMessage = "";
    }

    public async Task LoginAsync()
    {
        ErrorMessage = "";
        InfoMessage = "";

        AccountResult result;
        try
        {
            result = await _accounts.LoginAsync(Username, Password);
        }
        catch (Exception)
        {
            ErrorMessage = "Something went wrong. Please try again.";
            return;
        }

        // The password never stays in the box, whatever the outcome
        Password = "";

        if (result.Succeeded && result.Account is not null)
            _onLoggedIn(result.Account);
        else
            ErrorMessage = result.Error ?? "Incorrect user name or password.";
    }
}