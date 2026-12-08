using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Ingat.App.ViewModels.Desktop;

namespace Ingat.App.Views.Desktop;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

    public MainWindow()
    {
        InitializeComponent();

        // View plumbing only: the timer just tells the ViewModel "a second passed".
        _clock.Tick += (_, _) => (DataContext as MainWindowViewModel)?.Tick();
        _clock.Start();
    }

    private void OnDesktopPressed(object? sender, PointerPressedEventArgs e)
    {
        // Only react when the empty desktop itself was clicked, not an icon or window.
        if (ReferenceEquals(e.Source, sender) && DataContext is MainWindowViewModel vm)
            vm.ClickDesktop();
    }

    // Tells the ViewModel the desktop size so icons stay on the grid
    private void OnDesktopSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width <= 0 || e.NewSize.Height <= 0) return;
        (DataContext as MainWindowViewModel)?.UpdateDesktopSize(e.NewSize.Width, e.NewSize.Height);
    }
}