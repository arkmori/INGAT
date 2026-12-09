using System.Windows.Input;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.DTOs;

namespace Ingat.App.ViewModels.Game;

/// <summary>The main screen after login: sidebar, page area and status bar.</summary>
public sealed class MainShellViewModel : ViewModelBase, IBrowserPage
{
    private readonly Stack<NavItemViewModel> _back = new();
    private NavItemViewModel _currentItem;
    private PageViewModelBase _currentPage;

    public MainShellViewModel(AccountDto account, Action onLogout)
    {
        Account = account;

        NavItems = new[]
        {
            new NavItemViewModel(new HomePageViewModel(), "start.png", Select),
            new NavItemViewModel(new TicketsPageViewModel(), "readme.png", Select),
            new NavItemViewModel(new OrdersPageViewModel(), "programs.png", Select),
            new NavItemViewModel(new LogsReportsPageViewModel(), "history.png", Select),
        };

        LogoutCommand = new RelayCommand(onLogout);

        // Home is the first view
        _currentItem = NavItems[0];
        _currentPage = _currentItem.Page;
        _currentItem.IsSelected = true;
    }

    public event Action<PageNavigationKind>? Navigated;

    public AccountDto Account { get; }
    public string Username => Account.Username;
    public string StatusText => "Ready";

    public IReadOnlyList<NavItemViewModel> NavItems { get; }

    public PageViewModelBase CurrentPage { get => _currentPage; private set => SetProperty(ref _currentPage, value); }

    public ICommand LogoutCommand { get; }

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