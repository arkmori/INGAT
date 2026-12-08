using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Ingat.App.Cursors;
using Ingat.App.ViewModels.Desktop;

namespace Ingat.App.Views.Desktop;

/// <summary>Desktop icon. Code-behind only turns mouse input into X/Y updates on the ViewModel.</summary>
public partial class DesktopIconView : UserControl
{
    private const double DragThreshold = 4;

    private Canvas? _canvas;
    private bool _pressed;
    private bool _dragging;
    private Point _pressPoint;
    private double _startX, _startY;

    public DesktopIconView() => InitializeComponent();

    private DesktopIconViewModel? Vm => DataContext as DesktopIconViewModel;

    // Single click selects and arms a drag, double click opens
    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (Vm is null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        Vm.SelectCommand.Execute(null);

        _canvas = this.FindAncestorOfType<Canvas>();
        if (_canvas is null) return;

        _pressPoint = e.GetPosition(_canvas);
        _startX = Vm.X;
        _startY = Vm.Y;
        _pressed = true;
        _dragging = false;
        e.Pointer.Capture(this);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (!_pressed || Vm is null || _canvas is null) return;

        var p = e.GetPosition(_canvas);
        double dx = p.X - _pressPoint.X;
        double dy = p.Y - _pressPoint.Y;

        // Small movements are treated as a click, not a drag
        if (!_dragging)
        {
            if (Math.Abs(dx) < DragThreshold && Math.Abs(dy) < DragThreshold) return;
            _dragging = true;
            Cursor = RetroCursors.Move;
        }

        double maxX = Math.Max(0, _canvas.Bounds.Width - DesktopIconViewModel.IconWidth);
        double maxY = Math.Max(0, _canvas.Bounds.Height - DesktopIconViewModel.IconHeight);

        Vm.X = Math.Clamp(_startX + dx, 0, maxX);
        Vm.Y = Math.Clamp(_startY + dy, 0, maxY);
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_pressed) return;

        bool wasDragging = _dragging;
        _pressed = false;
        _dragging = false;
        e.Pointer.Capture(null);
        Cursor = null;

        if (wasDragging) Vm?.CompleteMove();
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e) =>
        Vm?.OpenCommand.Execute(null);
}