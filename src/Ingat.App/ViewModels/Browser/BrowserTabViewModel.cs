using System.Windows.Input;

namespace Ingat.App.ViewModels.Browser;

public sealed class BrowserTabViewModel : ViewModelBase
{
    private bool _isActive;
    private bool _isEnabled = true;
    private string _url;
    private readonly RelayCommand _selectCommand;

    public BrowserTabViewModel(string key, string title, string url, ViewModelBase content, bool canClose,
        Action<BrowserTabViewModel> onSelect, Action<BrowserTabViewModel> onClose)
    {
        Key = key;
        Title = title;
        _url = url;
        Content = content;
        CanClose = canClose;
        _selectCommand = new RelayCommand(_ => onSelect(this), _ => IsEnabled);
        CloseCommand = new RelayCommand(() => onClose(this));
    }

    public string Key { get; }
    public string Title { get; }
    public string? TutorialId => Key == BrowserViewModel.EmailsKey ? Ingat.App.ViewModels.Tutorial.TutorialIds.BrowserEmails : null;

    public string Url
    {
        get => _url;
        set => SetProperty(ref _url, value);
    }

    public ViewModelBase Content { get; }
    public bool CanClose { get; }

    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (SetProperty(ref _isEnabled, value)) _selectCommand.RaiseCanExecuteChanged();
        }
    }

    public ICommand SelectCommand => _selectCommand;
    public ICommand CloseCommand { get; }
}
