using System.Windows.Input;

namespace Ingat.App.ViewModels.Desktop;

public sealed class DesktopIconViewModel : ViewModelBase
{
    private bool _isSelected;

    public DesktopIconViewModel(DesktopAppDefinition definition, Action<DesktopIconViewModel> onSelect, Action<DesktopApp> onOpen)
    {
        Definition = definition;
        SelectCommand = new RelayCommand(() => onSelect(this));
        OpenCommand = new RelayCommand(() => onOpen(definition.App));
    }

    public DesktopAppDefinition Definition { get; }
    public string Title => Definition.Title;
    public string IconUri => Definition.IconUri;

    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }

    public ICommand SelectCommand { get; }
    public ICommand OpenCommand { get; }
}
