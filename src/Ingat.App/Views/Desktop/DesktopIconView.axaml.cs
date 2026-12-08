using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Ingat.App.ViewModels.Desktop;

namespace Ingat.App.Views.Desktop;

public partial class DesktopIconView : UserControl
{
    public DesktopIconView() => InitializeComponent();

    // Single click selects, double click opens (classic desktop behaviour).
    private void OnPressed(object? sender, PointerPressedEventArgs e) =>
        (DataContext as DesktopIconViewModel)?.SelectCommand.Execute(null);

    private void OnDoubleTapped(object? sender, TappedEventArgs e) =>
        (DataContext as DesktopIconViewModel)?.OpenCommand.Execute(null);
}
