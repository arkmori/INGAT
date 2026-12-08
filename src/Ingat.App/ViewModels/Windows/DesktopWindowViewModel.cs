using System.Windows.Input;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Windows;

/// <summary>State of one window on the retro desktop (position, size, z-order, content).</summary>
public sealed class DesktopWindowViewModel : ViewModelBase
{
    private double _x, _y, _width, _height;
    private bool _isMinimized, _isActive;
    private int _zIndex;

    public DesktopWindowViewModel(WindowManagerService manager, string key, string title, string iconUri,
        ViewModelBase content, double width, double height, bool canMinimize = true, bool canResize = true)
    {
        Key = key;
        Title = title;
        IconUri = iconUri;
        Content = content;
        _width = width;
        _height = height;
        CanMinimize = canMinimize;
        CanResize = canResize;

        CloseCommand = new RelayCommand(() => manager.Close(this));
        MinimizeCommand = new RelayCommand(() => manager.Minimize(this));
        ActivateCommand = new RelayCommand(() => manager.Activate(this));
        TaskbarCommand = new RelayCommand(() => manager.TaskbarClick(this));
    }

    public string Key { get; }
    public string Title { get; }
    public string IconUri { get; }
    public ViewModelBase Content { get; }
    public bool CanMinimize { get; }
    public bool CanResize { get; }
    public double MinWidth { get; init; } = 320;
    public double MinHeight { get; init; } = 160;

    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }
    public double Width { get => _width; set => SetProperty(ref _width, value); }
    public double Height { get => _height; set => SetProperty(ref _height, value); }
    public bool IsMinimized { get => _isMinimized; set => SetProperty(ref _isMinimized, value); }
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }
    public int ZIndex { get => _zIndex; set => SetProperty(ref _zIndex, value); }

    public ICommand CloseCommand { get; }
    public ICommand MinimizeCommand { get; }
    public ICommand ActivateCommand { get; }
    public ICommand TaskbarCommand { get; }
}
