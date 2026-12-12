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
    private readonly NavItemViewModel _homeItem;
    private readonly NavItemViewModel _ordersItem;
    private readonly ITutorialEvents _tutorial;
    private readonly RunHistoryService? _runHistory;
    private RunPhase _lastPhase;
    private readonly IReadOnlyList<IDisposable> _disposablePages;
    private readonly Stack<NavItemViewModel> _back = new();
    private NavItemViewModel _currentItem;
    private PageViewModelBase _currentPage;

    public MainShellViewModel(AccountDto account, LogisticsRunService logistics, ShiftObjectivesService objectives,
        TicketService tickets, ISoundEffects sfx, IShiftCompletePresenter shiftScreen, Action onLogout,
        IShiftReportPresenter? reportPresenter = null, ITutorialEvents? tutorial = null,
        RunHistoryService? runHistory = null)
    {
        Account = account;
        _logistics = logistics;
        _objectives = objectives;
        _shiftScreen = shiftScreen;
        _reportPresenter = reportPresenter ?? new NullShiftReportPresenter();
        _tutorial = tutorial ?? NullTutorialEvents.Instance;
        _runHistory = runHistory;
        _lastPhase = logistics.Phase;
        _orders = new OrdersPageViewModel(logistics, sfx, shiftScreen, objectives, _tutorial);

        // Logging out after the shift was ended shows the "Shift complete" moment;
        // leaving in the middle of a shift just puts things down
        EndShiftCommand = _orders.EndShiftCommand;
        LogoutCommand = new RelayCommand(() =>
        {
            objectives.MarkLoggedOut();
            if (logistics.CurrentShift == 1 && logistics.Phase != RunPhase.Working &&
                objectives.Objectives.Count > 0 && objectives.Objectives.All(objective => objective.IsComplete))
                _tutorial.Report(TutorialEvent.TutorialShiftEnded);
            _reportPresenter.Close();

            if (logistics.Phase == RunPhase.Working)
            {
                sfx.PlayPutDown();
                shiftScreen.RestoreMusic();
            }
            else
            {
                // The music stays quiet for the jingle and comes back once it has ended
                shiftScreen.Show(sfx.PlayShiftComplete(), restoreMusicAfter: true);
            }

            onLogout();
        });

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

        _homeItem = NavItems[0];
        _ordersItem = NavItems[2];

        // Home is the first view
        _currentItem = NavItems[0];
        _currentPage = _currentItem.Page;
        _currentItem.IsSelected = true;

        _logistics.Changed += OnLogisticsChanged;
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
        _orders.Dispose();
        foreach (var page in _disposablePages) page.Dispose();
    }

    private void OnLogisticsChanged()
    {
        // The shift has just ended: the Shift Report window pops out
        bool shiftJustEnded = _lastPhase == RunPhase.Working && _logistics.Phase == RunPhase.ReviewingResults;
        _lastPhase = _logistics.Phase;

        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsWorking));

        if (shiftJustEnded && _objectives.HasReport) ShowShiftReport();
    }

    private void ShowShiftReport()
    {
        var report = _objectives.BuildShiftReport();
        if (report is null) return;
        _runHistory?.RecordShift(_logistics.RunId, report);
        _reportPresenter.Show(new ShiftReportViewModel(report, viewResult: OpenOrders, nextShift: ContinueFromReport));
    }

    // VIEW RESULT: the detailed results are on the Orders page
    private void OpenOrders() => Select(_ordersItem);

    // NEXT SHIFT: same as "Start next shift" on the results page; after the last shift this shows the final score
    private void ContinueFromReport()
    {
        bool wasFinal = _logistics.LastResult?.IsFinalShift == true;
        if (wasFinal) _runHistory?.CompleteRun(_logistics.RunId, Username);
        _shiftScreen.RestoreMusic();
        _logistics.ContinueToNextShift();
        Select(wasFinal ? _ordersItem : _homeItem);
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
