using System.Windows.Input;
using Ingat.App.ViewModels.Browser;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Application.Validation;

namespace Ingat.App.ViewModels.Game;

public sealed class CreateAccountViewModel : ViewModelBase, IRefreshable
{
    private readonly AccountService _accounts;
    private readonly Action<AccountDto> _onCreated;
    private string _username = "";
    private string _password = "";
    private string _confirmPassword = "";
    private string _errorMessage = "";

    public CreateAccountViewModel(AccountService accounts, Action<AccountDto> onCreated, Action onCancel)
    {
        _accounts = accounts;
        _onCreated = onCreated;

        CreateCommand = new AsyncRelayCommand(CreateAsync);
        CancelCommand = new RelayCommand(onCancel);
    }

    public string Username { get => _username; set => SetProperty(ref _username, value ?? string.Empty); }
    public string Password { get => _password; set => SetProperty(ref _password, value ?? string.Empty); }
    public string ConfirmPassword { get => _confirmPassword; set => SetProperty(ref _confirmPassword, value ?? string.Empty); }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => ErrorMessage.Length > 0;

    public string RulesText =>
        $"User name: {AccountRules.UsernameMinLength} to {AccountRules.UsernameMaxLength} letters, numbers or underscores. " +
        $"Password: at least {AccountRules.PasswordMinLength} characters with an uppercase letter, a number and a special symbol.";

    public event Action? WeakPasswordRejected;

    public ICommand CreateCommand { get; }
    public ICommand CancelCommand { get; }

    // Clears the form and any message, like reloading the page
    public void Refresh()
    {
        Username = "";
        Password = "";
        ConfirmPassword = "";
        ErrorMessage = "";
    }

    public async Task CreateAsync()
    {
        ErrorMessage = "";
        bool weakPassword = AccountRules.ValidateUsername(Username) is null &&
            AccountRules.ValidatePassword(Password) is not null;

        AccountResult result;
        try
        {
            result = await _accounts.CreateAccountAsync(Username, Password, ConfirmPassword);
        }
        catch (Exception)
        {
            ErrorMessage = "Something went wrong. Please try again.";
            return;
        }

        // Passwords are cleared after every attempt
        Password = "";
        ConfirmPassword = "";

        if (result.Succeeded && result.Account is not null)
            _onCreated(result.Account);
        else
        {
            ErrorMessage = result.Error ?? "The account could not be created.";
            if (weakPassword) WeakPasswordRejected?.Invoke();
        }
    }
}
