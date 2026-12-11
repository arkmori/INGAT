using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game;

/// <summary>The main screen after login: sidebar, page area and status bar.</summary>
public sealed class MainShellViewModel : ViewModelBase, IBrowserPage, IDisposable
{
    private readonly LogisticsRunService _logistics;
    private readonly OrdersPageViewModel _orders;
    private readonly IReadOnlyList<IDisposable> _disposablePages;
    private readonly Stack<NavItemViewModel> _back = new();
    private NavItemViewModel _currentItem;
    private PageViewModelBase _currentPage;

    public MainShellViewModel(AccountDto account, LogisticsRunService logistics, ShiftObjectivesService objectives,
        TicketService tickets, ISoundEffects sfx, IShiftCompletePresenter shiftScreen, Action onLogout)
    {
        Account = account;
        _logistics = logistics;
        _orders = new OrdersPageViewModel(logistics, sfx, shiftScreen);

        // Logging out after the shift was ended shows the "Shift complete" moment;
        // leaving in the middle of a shift just puts things down
        EndShiftCommand = _orders.EndShiftCommand;
        LogoutCommand = new RelayCommand(() =>
        {
            objectives.MarkLoggedOut();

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
        var ticketsPage = new TicketsPageViewModel(logistics, tickets, sfx);
        var inventory = new InventoryPageViewModel(logistics, sfx);
        var reports = new LogsReportsPageViewModel(objectives, sfx);
        _disposablePages = new IDisposable[] { home, ticketsPage, inventory, reports };

        NavItems = new[]
        {
            new NavItemViewModel(home, "start.png", Select),
            new NavItemViewModel(ticketsPage, "readme.png", Select),
            new NavItemViewModel(_orders, "programs.png", Select),
            new NavItemViewModel(inventory, "manual.png", Select),
            new NavItemViewModel(reports, "history.png", Select),
        };

        // Home is the first view
        _currentItem = NavItems[0];
        _currentPage = _currentItem.Page;
        _currentItem.IsSelected = true;

        _logistics.Changed += OnLogisticsChanged;
    }

    public event Action<PageNavigationKind>? Navigated;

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
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsWorking));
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
    }

    private void Show(NavItemViewModel item)
    {
        _currentItem = item;
        foreach (var nav in NavItems) nav.IsSelected = ReferenceEquals(nav, item);
        CurrentPage = item.Page;
    }
}
