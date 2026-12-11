using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;

namespace Ingat.App.ViewModels.Game;

/// <summary>The INGAT tab. Switches between the login, create account and main screens.</summary>
public sealed class GameViewModel : ViewModelBase, IBrowserPage, IDisposable
{
    private readonly AccountService _accounts;
    private readonly LogisticsRunService _logistics;
    private readonly ShiftObjectivesService _objectives;
    private readonly TicketService _tickets;
    private readonly ThreatLog _threats;
    private readonly ISoundEffects _sfx;
    private readonly Stack<ViewModelBase> _back = new();
    private ViewModelBase _currentScreen;

    public GameViewModel(AccountService accounts, LogisticsRunService logistics,
        ShiftObjectivesService? objectives = null, TicketService? tickets = null, ThreatLog? threats = null,
        ISoundEffects? sfx = null)
    {
        _accounts = accounts;
        _logistics = logistics;
        _tickets = tickets ?? new TicketService(new InMemoryTicketSeed());
        _threats = threats ?? new ThreatLog();
        _objectives = objectives ?? new ShiftObjectivesService(logistics, _tickets, _threats);
        _sfx = sfx ?? new NullSoundEffects();
        _currentScreen = NewLoginScreen("", "");
    }

    public event Action<PageNavigationKind>? Navigated;

    public ViewModelBase CurrentScreen
    {
        get => _currentScreen;
        private set => SetProperty(ref _currentScreen, value);
    }

    // Returns to the previous screen. Back never crosses the login: it stops at the first view of each side.
    public void GoBack()
    {
        if (CurrentScreen is MainShellViewModel shell)
        {
            shell.GoBack();
            return;
        }

        if (_back.Count > 0) CurrentScreen = _back.Pop();
    }

    // Resets the screen the player is on. The player stays logged in.
    public void Refresh() => (CurrentScreen as IRefreshable)?.Refresh();

    public void Dispose() => (CurrentScreen as IDisposable)?.Dispose();

    private LoginViewModel NewLoginScreen(string username, string infoMessage) =>
        new(_accounts, ShowMain, ShowCreateAccount, username, infoMessage);

    // Login is the first view, so showing it clears the history
    private void ShowLogin(string username = "", string infoMessage = "")
    {
        // Leaving the main screen: its pages stop listening to the run
        (CurrentScreen as IDisposable)?.Dispose();
        _back.Clear();
        CurrentScreen = NewLoginScreen(username, infoMessage);
        Navigated?.Invoke(PageNavigationKind.Reset);
    }

    private void ShowCreateAccount()
    {
        _back.Push(CurrentScreen);
        CurrentScreen = new CreateAccountViewModel(
            _accounts,
            account => ShowLogin(account.Username, "Account created. Log in to continue."),
            () => ShowLogin());
        Navigated?.Invoke(PageNavigationKind.Forward);
    }

    // Home is the first view after login, so showing the main screen clears the history
    private void ShowMain(AccountDto account)
    {
        // Every login starts a new run at the opening state of Shift 1
        _logistics.Reset();
        _objectives.StartRun(account.Username);
        var shell = new MainShellViewModel(account, _logistics, _objectives, _tickets, _threats, _sfx, () => ShowLogin());
        shell.Navigated += kind => Navigated?.Invoke(kind);

        _back.Clear();
        CurrentScreen = shell;
        Navigated?.Invoke(PageNavigationKind.Reset);
    }
}