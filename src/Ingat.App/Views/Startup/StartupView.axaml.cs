using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ingat.App.Views.Startup;

/// <summary>The opening picture. Its CLOCK IN button raises <see cref="ClockedIn"/>; the window does the rest.</summary>
public partial class StartupView : UserControl
{
    private bool _clicked;

    public StartupView()
    {
        InitializeComponent();
    }

    public event EventHandler? ClockedIn;

    private void OnClockInClick(object? sender, RoutedEventArgs e)
    {
        if (_clicked) return; // ignore extra clicks while the transition plays
        _clicked = true;
        ClockedIn?.Invoke(this, EventArgs.Empty);
    }
}
