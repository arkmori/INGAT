using System.Windows.Input;
using Ingat.App.ViewModels.Game.Pages;

namespace Ingat.App.ViewModels.Game;

/// <summary>One sidebar button that opens a page.</summary>
public sealed class NavItemViewModel : ViewModelBase
{
    private bool _isSelected;

    public NavItemViewModel(PageViewModelBase page, string iconFile, Action<NavItemViewModel> onSelect)
    {
        Page = page;
        IconUri = $"avares://Ingat.App/Assets/Icons/{iconFile}";
        SelectCommand = new RelayCommand(() => onSelect(this));
    }

    public PageViewModelBase Page { get; }
    public string Title => Page.Title;
    public string IconUri { get; }
    public string? TutorialId { get; init; }

    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }

    public ICommand SelectCommand { get; }
}
