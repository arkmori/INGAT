using System.Windows.Input;

namespace Ingat.App.ViewModels.Browser;

public sealed class EmailFolderViewModel : ViewModelBase
{
    private bool _isSelected;

    public EmailFolderViewModel(string name, Action<EmailFolderViewModel> onSelect)
    {
        Name = name;
        SelectCommand = new RelayCommand(() => onSelect(this));
    }

    public string Name { get; }
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }

    public ICommand SelectCommand { get; }
}