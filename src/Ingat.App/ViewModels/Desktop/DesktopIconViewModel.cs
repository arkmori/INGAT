using System.Windows.Input;
using Ingat.App.ViewModels.Tutorial;

namespace Ingat.App.ViewModels.Desktop;

public sealed class DesktopIconViewModel : ViewModelBase
{
    public const double IconWidth = 88;
    public const double IconHeight = 96;

    private readonly Action<DesktopIconViewModel> _onMoved;
    private bool _isSelected;
    private double _x, _y;

    public DesktopIconViewModel(DesktopAppDefinition definition, Action<DesktopIconViewModel> onSelect,
        Action<DesktopApp> onOpen, Action<DesktopIconViewModel> onMoved)
    {
        Definition = definition;
        _onMoved = onMoved;
        SelectCommand = new RelayCommand(() => onSelect(this));
        OpenCommand = new RelayCommand(() => onOpen(definition.App));
    }

    public DesktopAppDefinition Definition { get; }
    public string Title => Definition.Title;
    public string IconUri => Definition.IconUri;
    public string? TutorialId => Definition.App == DesktopApp.Play ? TutorialIds.DesktopIngatIcon : null;

    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }

    public ICommand SelectCommand { get; }
    public ICommand OpenCommand { get; }

    // Called by the view when a drag ends so the new position gets saved
    public void CompleteMove() => _onMoved(this);
}
