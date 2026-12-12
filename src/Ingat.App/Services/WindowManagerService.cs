using System.Collections.ObjectModel;
using Ingat.App.ViewModels;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.Services;

/// <summary>
/// The desktop "window manager": opens, closes, minimizes and stacks windows.
/// Pure logic with no Avalonia types, so it can be unit tested.
/// </summary>
public sealed class WindowManagerService
{
    private int _zCounter;
    private int _openedCount;
    private double _desktopWidth, _desktopHeight;

    public ObservableCollection<DesktopWindowViewModel> Windows { get; } = new();

    public DesktopWindowViewModel? ActiveWindow => Windows.FirstOrDefault(w => w.IsActive);

    /// <summary>Opens a window, or brings the existing one with the same key to the front.</summary>
    public DesktopWindowViewModel Open(string key, string title, string iconUri, ViewModelBase content,
        double width, double height, bool canMinimize = true, bool canResize = true, bool disposeContentOnClose = true)
    {
        var existing = Windows.FirstOrDefault(w => w.Key == key);
        if (existing is not null)
        {
            Activate(existing);
            return existing;
        }

        int slot = _openedCount++ % 6; // cascade like a real desktop
        var window = new DesktopWindowViewModel(this, key, title, iconUri, content, width, height, canMinimize, canResize, disposeContentOnClose)
        {
            X = 260 + slot * 28,
            Y = 30 + slot * 28
        };
        window.FitTo(_desktopWidth, _desktopHeight);
        Windows.Add(window);
        Activate(window);
        return window;
    }

    /// <summary>The desktop area changed size (window resized, full screen switched): fit every window inside it.</summary>
    public void FitToDesktop(double width, double height)
    {
        _desktopWidth = width;
        _desktopHeight = height;
        foreach (var window in Windows) window.FitTo(width, height);
    }

    public void Activate(DesktopWindowViewModel window)
    {
        if (!Windows.Contains(window)) return;
        foreach (var other in Windows)
            if (!ReferenceEquals(other, window)) other.IsActive = false;

        window.IsMinimized = false;
        window.IsActive = true;
        window.ZIndex = ++_zCounter;
    }

    public void Minimize(DesktopWindowViewModel window)
    {
        if (!window.CanMinimize) return;
        window.IsMinimized = true;
        window.IsActive = false;
        ActivateTopmost();
    }

    public void Close(DesktopWindowViewModel window, bool forceDispose = false)
    {
        if (!Windows.Remove(window)) return;
        if (forceDispose || window.DisposeContentOnClose) (window.Content as IDisposable)?.Dispose();
        window.IsActive = false;
        ActivateTopmost();
    }

    public void CloseActive()
    {
        var active = ActiveWindow;
        if (active is not null) Close(active);
    }

    /// <summary>Taskbar button behaviour: restore/focus, or minimize if already in front.</summary>
    public void TaskbarClick(DesktopWindowViewModel window)
    {
        if (window.IsMinimized || !window.IsActive) Activate(window);
        else Minimize(window);
    }

    private void ActivateTopmost()
    {
        var next = Windows.Where(w => !w.IsMinimized).OrderByDescending(w => w.ZIndex).FirstOrDefault();
        if (next is not null) Activate(next);
    }
}
