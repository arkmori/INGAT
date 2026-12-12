using System.Windows.Input;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Windows;

/// <summary>State of one window on the retro desktop (position, size, z-order, content).</summary>
public sealed class DesktopWindowViewModel : ViewModelBase
{
    private double _x, _y, _width, _height;
    private bool _isMinimized, _isActive;
    private int _zIndex;
    private bool _fitting;

    public DesktopWindowViewModel(WindowManagerService manager, string key, string title, string iconUri,
        ViewModelBase content, double width, double height, bool canMinimize = true, bool canResize = true,
        bool disposeContentOnClose = true)
    {
        Key = key;
        Title = title;
        IconUri = iconUri;
        Content = content;
        _width = width;
        _height = height;
        PreferredWidth = width;
        PreferredHeight = height;
        CanMinimize = canMinimize;
        CanResize = canResize;
        DisposeContentOnClose = disposeContentOnClose;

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
    public bool DisposeContentOnClose { get; }
    public double MinWidth { get; init; } = 320;
    public double MinHeight { get; init; } = 160;

    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }
    public double Width
    {
        get => _width;
        set { if (SetProperty(ref _width, value) && !_fitting) PreferredWidth = value; }
    }

    public double Height
    {
        get => _height;
        set { if (SetProperty(ref _height, value) && !_fitting) PreferredHeight = value; }
    }

    /// <summary>The size the window wants (what the app asked for, or what the player resized it to).</summary>
    public double PreferredWidth { get; private set; }
    public double PreferredHeight { get; private set; }

    /// <summary>
    /// Keeps the window inside a desktop of the given size. It shrinks when the desktop is small and goes back to
    /// its wanted size when the desktop grows again (for example windowed -> full screen).
    /// </summary>
    public void FitTo(double desktopWidth, double desktopHeight)
    {
        if (desktopWidth <= 0 || desktopHeight <= 0) return;

        _fitting = true;
        Width = Math.Min(PreferredWidth, desktopWidth);
        Height = Math.Min(PreferredHeight, desktopHeight);
        _fitting = false;

        X = Math.Clamp(X, 0, Math.Max(0, desktopWidth - Width));
        Y = Math.Clamp(Y, 0, Math.Max(0, desktopHeight - Height));
    }
    public bool IsMinimized { get => _isMinimized; set => SetProperty(ref _isMinimized, value); }
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }
    public int ZIndex { get => _zIndex; set => SetProperty(ref _zIndex, value); }

    public ICommand CloseCommand { get; }
    public ICommand MinimizeCommand { get; }
    public ICommand ActivateCommand { get; }
    public ICommand TaskbarCommand { get; }
}
