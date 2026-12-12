using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Tutorial;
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
    private readonly IShiftCompletePresenter _shiftScreen;
    private readonly IShiftReportPresenter _reportPresenter;
    private readonly ITutorialEvents _tutorial;
    private readonly RunHistoryService? _runHistory;
    private readonly RunProgressStore? _progress;
    private readonly Stack<ViewModelBase> _back = new();
    private ViewModelBase _currentScreen;
    private AccountDto? _activeAccount;
    private AccountDto? _phishingTutorialAccount;
    private bool _loginPhishingEventActive;
    private readonly List<(string Source, bool Accepted)> _pendingThreats = new();

    public GameViewModel(AccountService accounts, LogisticsRunService logistics,
        ShiftObjectivesService? objectives = null, TicketService? tickets = null, ThreatLog? threats = null,
        ISoundEffects? sfx = null, IShiftCompletePresenter? shiftScreen = null,
        IShiftReportPresenter? reportPresenter = null, ITutorialEvents? tutorial = null,
        RunHistoryService? runHistory = null, RunProgressStore? progress = null)
    {
        _accounts = accounts;
        _logistics = logistics;
        _tickets = tickets ?? new TicketService(new InMemoryTicketSeed());
        _threats = threats ?? new ThreatLog();
        _objectives = objectives ?? new ShiftObjectivesService(logistics, _tickets, _threats);
        _sfx = sfx ?? new NullSoundEffects();
        _shiftScreen = shiftScreen ?? new NullShiftCompletePresenter();
        _reportPresenter = reportPresenter ?? new NullShiftReportPresenter();
        _tutorial = tutorial ?? NullTutorialEvents.Instance;
        _runHistory = runHistory;
        _progress = progress;
        _currentScreen = NewLoginScreen("", "");
    }

    public event Action<PageNavigationKind>? Navigated;
    public event Action<bool>? LoginPhishingDomainEventChanged;
    public event Action<bool>? AuthenticationStateChanged;
    public event Action? TicketsTabOpened;
    public bool IsLoginPhishingEventActive => _loginPhishingEventActive;
    public bool IsLoggedIn => CurrentScreen is MainShellViewModel;
    public ViewModelBase CurrentScreen
    {
        get => _currentScreen;
        private set
        {
            bool wasLoggedIn = IsLoggedIn;
            if (!SetProperty(ref _currentScreen, value)) return;
            bool isLoggedIn = IsLoggedIn;
            if (wasLoggedIn != isLoggedIn)
            {
                OnPropertyChanged(nameof(IsLoggedIn));
                AuthenticationStateChanged?.Invoke(isLoggedIn);
            }
        }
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

    public async Task<bool> CompleteLoginPhishingTutorialAsync()
    {
        var tutorialAccount = _phishingTutorialAccount ?? _activeAccount;
        if (!_loginPhishingEventActive || tutorialAccount is null) return false;

        bool saved;
        try
        {
            saved = await _accounts.CompleteLoginPhishingTutorialAsync(tutorialAccount.Id);
        }
        catch (Exception)
        {
            return false;
        }

        if (!saved) return false;

        if (_activeAccount?.Id == tutorialAccount.Id)
            _activeAccount = _activeAccount with { HasCompletedLoginPhishingTutorial = true };

        _phishingTutorialAccount = null;
        _loginPhishingEventActive = false;
        RecordThreatEvent("Phishing domain", false);
        LoginPhishingDomainEventChanged?.Invoke(false);
        return true;
    }

    public void RecordThreatEvent(string source, bool accepted)
    {
        if (IsLoggedIn)
        {
            _objectives.RecordThreat(source, accepted);
            return;
        }

        if (!_pendingThreats.Any(threat => threat.Source == source))
            _pendingThreats.Add((source, accepted));
    }

    private LoginViewModel NewLoginScreen(string username, string infoMessage) =>
        new(_accounts, ShowMain, ShowCreateAccount, username, infoMessage);

    // Login is the first view, so showing it clears the history
    private void ShowLogin(string username = "", string infoMessage = "")
    {
        _activeAccount = null;
        // Leaving the main screen: its pages stop listening to the run
        (CurrentScreen as IDisposable)?.Dispose();
        _back.Clear();
        CurrentScreen = NewLoginScreen(username, infoMessage);
        Navigated?.Invoke(PageNavigationKind.Reset);
    }

    private void ShowPostRegistrationLogin(AccountDto account)
    {
        _tutorial.Report(TutorialEvent.AccountCreated);
        _phishingTutorialAccount = account;
        ShowLogin(account.Username, "Account created. Log in to continue.");
        _loginPhishingEventActive = !account.HasCompletedLoginPhishingTutorial;

        if (_loginPhishingEventActive)
            LoginPhishingDomainEventChanged?.Invoke(true);
    }

    private void ShowCreateAccount()
    {
        _back.Push(CurrentScreen);
        var create = new CreateAccountViewModel(
            _accounts,
            ShowPostRegistrationLogin,
            () =>
            {
                ShowLogin();
                _tutorial.Report(TutorialEvent.CreateAccountCancelled);
            });
        create.WeakPasswordRejected += () => _tutorial.Report(TutorialEvent.WeakPasswordRejected);
        CurrentScreen = create;
        Navigated?.Invoke(PageNavigationKind.Forward);
        _tutorial.Report(TutorialEvent.CreateAccountScreenShown);
    }

    // Home is the first view after login, so showing the main screen clears the history
    private void ShowMain(AccountDto account)
    {
        _activeAccount = account;
        if (!_loginPhishingEventActive && !account.HasCompletedLoginPhishingTutorial)
        {
            _phishingTutorialAccount = account;
            _loginPhishingEventActive = true;
            LoginPhishingDomainEventChanged?.Invoke(true);
        }

        // A saved run resumes where the player left it, otherwise a new run starts at Shift 1
        _logistics.Reset();
        _objectives.StartRun(account.Username);
        if (_progress?.Load(account.Id) is { } saved)
        {
            _objectives.Restore(saved.Run);
            _runHistory?.RestoreShifts(saved.Run.Logistics.RunId, saved.Shifts);
        }
        foreach (var threat in _pendingThreats)
            _objectives.RecordThreat(threat.Source, threat.Accepted);
        _pendingThreats.Clear();
        var shell = new MainShellViewModel(account, _logistics, _objectives, _tickets, _sfx, _shiftScreen,
            () => ShowLogin(), _reportPresenter, _tutorial, _runHistory,
            () => SaveProgress(account.Id));
        shell.Navigated += kind => Navigated?.Invoke(kind);
        shell.TicketsOpened += OnTicketsOpened;

        _back.Clear();
        CurrentScreen = shell;
        Navigated?.Invoke(PageNavigationKind.Reset);
        _tutorial.Report(TutorialEvent.LoggedIn);
    }

    private void SaveProgress(Guid accountId)
    {
        if (_progress is null) return;

        if (_logistics.Phase == RunPhase.Complete) _progress.Delete(accountId);
        else _progress.Save(accountId,
            new SavedProgress(_objectives.Capture(), _runHistory?.ActiveShifts(_logistics.RunId) ?? new()));
    }

    // Notify the browser first: it may show the update challenge before the tutorial advances.
    private void OnTicketsOpened()
    {
        TicketsTabOpened?.Invoke();
        _tutorial.Report(TutorialEvent.TicketsOpened);
    }
}
