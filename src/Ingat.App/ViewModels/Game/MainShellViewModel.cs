using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.App.ViewModels.Tutorial;
using Ingat.App.ViewModels.Windows;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game;

/// <summary>The main screen after login: sidebar, page area and status bar.</summary>
public sealed class MainShellViewModel : ViewModelBase, IBrowserPage, IDisposable
{
    private readonly LogisticsRunService _logistics;
    private readonly OrdersPageViewModel _orders;
    private readonly ShiftObjectivesService _objectives;
    private readonly IShiftCompletePresenter _shiftScreen;
    private readonly IShiftReportPresenter _reportPresenter;
    private readonly NavItemViewModel _reportsItem;
    private readonly ITutorialEvents _tutorial;
    private readonly RunHistoryService? _runHistory;
    private readonly ISoundEffects _sfx;
    private readonly Action _onLogout;
    private readonly Action _saveProgress;
    private RunPhase _lastPhase;
    private bool _tutorialCompleteShown;
    private readonly IReadOnlyList<IDisposable> _disposablePages;
    private readonly Stack<NavItemViewModel> _back = new();
    private NavItemViewModel _currentItem;
    private PageViewModelBase _currentPage;

    public MainShellViewModel(AccountDto account, LogisticsRunService logistics, ShiftObjectivesService objectives,
        TicketService tickets, ISoundEffects sfx, IShiftCompletePresenter shiftScreen, Action onLogout,
        IShiftReportPresenter? reportPresenter = null, ITutorialEvents? tutorial = null,
        RunHistoryService? runHistory = null, Action? saveProgress = null)
    {
        Account = account;
        _logistics = logistics;
        _objectives = objectives;
        _shiftScreen = shiftScreen;
        _reportPresenter = reportPresenter ?? new NullShiftReportPresenter();
        _tutorial = tutorial ?? NullTutorialEvents.Instance;
        _runHistory = runHistory;
        _sfx = sfx;
        _onLogout = onLogout;
        _saveProgress = saveProgress ?? (() => { });
        _lastPhase = logistics.Phase;
        _orders = new OrdersPageViewModel(logistics, sfx, shiftScreen, objectives, _tutorial);

        EndShiftCommand = _orders.EndShiftCommand;
        LogoutCommand = new RelayCommand(Logout);

        var home = new HomePageViewModel(objectives);
        var ticketsPage = new TicketsPageViewModel(logistics, tickets, sfx, _tutorial);
        var inventory = new InventoryPageViewModel(logistics, sfx);
        var reports = new LogsReportsPageViewModel(objectives, sfx, _tutorial);
        _disposablePages = new IDisposable[] { home, ticketsPage, inventory, reports };

        NavItems = new[]
        {
            new NavItemViewModel(home, "start.png", Select),
            new NavItemViewModel(ticketsPage, "readme.png", Select) { TutorialId = TutorialIds.NavTickets },
            new NavItemViewModel(_orders, "programs.png", Select) { TutorialId = TutorialIds.NavOrders },
            new NavItemViewModel(inventory, "manual.png", Select) { TutorialId = TutorialIds.NavInventory },
            new NavItemViewModel(reports, "history.png", Select) { TutorialId = TutorialIds.NavReports },
        };

        _reportsItem = NavItems[4];

        // Home is the first view
        _currentItem = NavItems[0];
        _currentPage = _currentItem.Page;
        _currentItem.IsSelected = true;

        _logistics.Changed += OnLogisticsChanged;
        _tutorial.Completed += OnTutorialCompleted;
    }

    public event Action<PageNavigationKind>? Navigated;
    public event Action? TicketsOpened;

    public AccountDto Account { get; }
    public string Username => Account.Username;
    // The status bar shows where the player is in the week
    public string StatusText => _logistics.ShiftLabel;

    public IReadOnlyList<NavItemViewModel> NavItems { get; }

    public PageViewModelBase CurrentPage { get => _currentPage; private set => SetProperty(ref _currentPage, value); }

    public ICommand EndShiftCommand { get; }
    public ICommand LogoutCommand { get; }

    // The End shift button only shows while the shift is still being worked
    public bool IsWorking => _logistics.Phase == RunPhase.Working;

    public void Dispose()
    {
        _logistics.Changed -= OnLogisticsChanged;
        _tutorial.Completed -= OnTutorialCompleted;
        _orders.Dispose();
        foreach (var page in _disposablePages) page.Dispose();
    }

    private void OnLogisticsChanged()
    {
        bool shiftJustEnded = _lastPhase == RunPhase.Working && _logistics.Phase == RunPhase.ReviewingResults;
        _lastPhase = _logistics.Phase;

        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsWorking));

        if (shiftJustEnded) _tutorial.Report(TutorialEvent.ShiftEndClicked);
    }

    // Once the shift is ended, logging out opens the summary; the player leaves from there
    private void Logout()
    {
        _objectives.MarkLoggedOut();

        if (_logistics.Phase == RunPhase.ReviewingResults && _objectives.HasReport)
        {
            ShowShiftReport();
            _saveProgress();
            if (_logistics.CurrentShift == 1 && _objectives.Objectives.Count > 0 &&
                _objectives.Objectives.All(objective => objective.IsComplete))
                _tutorial.Report(TutorialEvent.TutorialShiftEnded);
            return;
        }

        _saveProgress();
        LeaveWorkstation(shiftFinished: _logistics.Phase != RunPhase.Working);
    }

    private void LeaveWorkstation(bool shiftFinished)
    {
        _reportPresenter.Close();

        if (shiftFinished)
        {
            // The music stays quiet for the jingle and comes back once it has ended
            _shiftScreen.Show(_sfx.PlayShiftComplete(), restoreMusicAfter: true);
        }
        else
        {
            _sfx.PlayPutDown();
            _shiftScreen.RestoreMusic();
        }

        _onLogout();
    }

    private void ShowShiftReport()
    {
        var report = _objectives.BuildShiftReport();
        if (report is null) return;
        _runHistory?.RecordShift(_logistics.RunId, report);
        _reportPresenter.Show(new ShiftReportViewModel(report, viewResult: OpenReports, nextShift: ContinueFromReport));
    }

    private void OpenReports() => Select(_reportsItem);

    // The tutorial shift has been ended and its report is up (the next shift has not started)
    private bool IsTutorialEnding =>
        _logistics.Phase == RunPhase.ReviewingResults && _logistics.CurrentShift == 1 && _logistics.LastShift > 1;

    // Mane-san's last line is done: the "Tutorial complete" window pops out
    private void OnTutorialCompleted()
    {
        if (IsTutorialEnding && !_tutorialCompleteShown) ShowTutorialComplete();
    }

    // BACK goes back to the shift report, START FIRST SHIFT carries on like NEXT SHIFT does
    private void ShowTutorialComplete()
    {
        _tutorialCompleteShown = true;
        _reportPresenter.Show(new TutorialCompleteViewModel(_logistics.LastShift,
            back: () =>
            {
                _tutorialCompleteShown = false;
                ShowShiftReport();
            },
            startFirstShift: ContinueFromReport));
    }

    // NEXT SHIFT: advances, saves and logs out; after the last shift this shows the final score instead.
    // The tutorial shift shows the "Tutorial complete" window first.
    private void ContinueFromReport()
    {
        if (IsTutorialEnding && !_tutorialCompleteShown)
        {
            ShowTutorialComplete();
            return;
        }

        _tutorialCompleteShown = false;
        bool wasFinal = _logistics.LastResult?.IsFinalShift == true;
        if (wasFinal) _runHistory?.CompleteRun(_logistics.RunId, Username);
        _logistics.ContinueToNextShift();
        _saveProgress();

        if (wasFinal)
        {
            _shiftScreen.RestoreMusic();
            Select(_reportsItem);
        }
        else LeaveWorkstation(shiftFinished: true);
    }

    // Returns to the page the player was on before
    public void GoBack()
    {
        if (_back.Count == 0) return;

        Show(_back.Pop());
    }

    // Resets the page the player is on
    public void Refresh() => CurrentPage.Refresh();

    // Called when the player clicks a sidebar button
    private void Select(NavItemViewModel item)
    {
        if (ReferenceEquals(item, _currentItem)) return;

        _back.Push(_currentItem);
        Show(item);
        Navigated?.Invoke(PageNavigationKind.Forward);
        if (item.Page is TicketsPageViewModel) TicketsOpened?.Invoke();
        if (item.Page is OrdersPageViewModel) _tutorial.Report(TutorialEvent.OrdersOpened);
        if (item.Page is InventoryPageViewModel) _tutorial.Report(TutorialEvent.InventoryOpened);
        if (item.Page is LogsReportsPageViewModel) _tutorial.Report(TutorialEvent.ReportsOpened);
    }

    private void Show(NavItemViewModel item)
    {
        _currentItem = item;
        foreach (var nav in NavItems) nav.IsSelected = ReferenceEquals(nav, item);
        CurrentPage = item.Page;
    }
}
