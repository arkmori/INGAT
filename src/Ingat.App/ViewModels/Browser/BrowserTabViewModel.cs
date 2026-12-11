using System.Windows.Input;

namespace Ingat.App.ViewModels.Browser;

public sealed class BrowserTabViewModel : ViewModelBase
{
    private bool _isActive;
    private string _url;

    public BrowserTabViewModel(string key, string title, string url, ViewModelBase content, bool canClose,
        Action<BrowserTabViewModel> onSelect, Action<BrowserTabViewModel> onClose)
    {
        Key = key;
        Title = title;
        _url = url;
        Content = content;
        CanClose = canClose;
        SelectCommand = new RelayCommand(() => onSelect(this));
        CloseCommand = new RelayCommand(() => onClose(this));
    }

    public string Key { get; }
    public string Title { get; }

    // Display-only text shown in the address bar. It is never navigated to.
    public string Url
    {
        get => _url;
        set => SetProperty(ref _url, value);
    }

    public ViewModelBase Content { get; }
    public bool CanClose { get; }

    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }

    public ICommand SelectCommand { get; }
    public ICommand CloseCommand { get; }
}
