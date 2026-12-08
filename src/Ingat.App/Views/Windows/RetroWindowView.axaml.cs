using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Ingat.App.Cursors;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.Views.Windows;

/// <summary>
/// A retro window frame. This code-behind only turns mouse input (drag / resize) into
/// updates of the window's ViewModel (X, Y, Width, Height). No game logic lives here.
/// </summary>
public partial class RetroWindowView : UserControl
{
    private DesktopWindowViewModel? Vm => DataContext as DesktopWindowViewModel;

    private Canvas? _canvas;
    private bool _dragging;
    private Point _dragOffset;

    private bool _resizing;
    private string _resizeMode = "";
    private Point _resizeStart;
    private double _startWidth, _startHeight;

    public RetroWindowView()
    {
        InitializeComponent();

        // Any click inside the window brings it to the front (tunnel = even if a child handles it).
        AddHandler(PointerPressedEvent, (_, _) => Vm?.ActivateCommand.Execute(null),
            RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    // ---------- Move ----------
    private void OnTitlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (Vm is null || sender is not Control titleBar) return;
        if (!e.GetCurrentPoint(titleBar).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null) return;

        _canvas = this.FindAncestorOfType<Canvas>();
        if (_canvas is null) return;

        var p = e.GetPosition(_canvas);
        _dragOffset = new Point(p.X - Vm.X, p.Y - Vm.Y);
        _dragging = true;
        titleBar.Cursor = RetroCursors.Move;
        e.Pointer.Capture(titleBar);
        e.Handled = true;
    }

    private void OnTitleMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging || Vm is null || _canvas is null) return;

        var p = e.GetPosition(_canvas);
        double minX = -(Vm.Width - 120);
        double maxX = Math.Max(minX, _canvas.Bounds.Width - 120);
        double maxY = Math.Max(0, _canvas.Bounds.Height - 30);

        Vm.X = Math.Clamp(p.X - _dragOffset.X, minX, maxX);
        Vm.Y = Math.Clamp(p.Y - _dragOffset.Y, 0, maxY);
    }

    private void OnTitleReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        e.Pointer.Capture(null);
        if (sender is Control titleBar) titleBar.Cursor = null; // fall back to inherited cursor
    }

    // ---------- Resize ----------
    private void OnResizePressed(object? sender, PointerPressedEventArgs e)
    {
        if (Vm is null || sender is not Control handle || handle.Tag is not string mode) return;
        if (!e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed) return;

        _canvas = this.FindAncestorOfType<Canvas>();
        if (_canvas is null) return;

        _resizeMode = mode;
        _resizeStart = e.GetPosition(_canvas);
        _startWidth = Vm.Width;
        _startHeight = Vm.Height;
        _resizing = true;
        e.Pointer.Capture(handle);
        e.Handled = true;
    }

    private void OnResizeMoved(object? sender, PointerEventArgs e)
    {
        if (!_resizing || Vm is null || _canvas is null) return;

        var p = e.GetPosition(_canvas);
        if (_resizeMode is "R" or "C")
            Vm.Width = Math.Max(Vm.MinWidth, _startWidth + (p.X - _resizeStart.X));
        if (_resizeMode is "B" or "C")
            Vm.Height = Math.Max(Vm.MinHeight, _startHeight + (p.Y - _resizeStart.Y));
    }

    private void OnResizeReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_resizing) return;
        _resizing = false;
        e.Pointer.Capture(null);
    }
}
