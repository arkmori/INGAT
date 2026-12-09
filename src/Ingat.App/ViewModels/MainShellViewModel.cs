using System.Windows.Input;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.DTOs;

namespace Ingat.App.ViewModels.Game;

/// <summary>The main screen after login: sidebar, page area and status bar.</summary>
public sealed class MainShellViewModel : ViewModelBase
{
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

        _currentPage = NavItems[0].Page;
        NavItems[0].IsSelected = true;
    }

    public AccountDto Account { get; }
    public string Username => Account.Username;
    public string StatusText => "Ready";

    public IReadOnlyList<NavItemViewModel> NavItems { get; }

    public PageViewModelBase CurrentPage { get => _currentPage; private set => SetProperty(ref _currentPage, value); }

    public ICommand LogoutCommand { get; }

    private void Select(NavItemViewModel item)
    {
        foreach (var nav in NavItems) nav.IsSelected = ReferenceEquals(nav, item);
        CurrentPage = item.Page;
    }
}