using Ingat.App.ViewModels;

namespace Ingat.App.Services;

/// <summary>Full screen or windowed. The Settings window changes it, the main window follows it (and reports back when F11 is used).</summary>
public sealed class DisplaySettings : ViewModelBase
{
    private bool _isFullScreen = true;

    public bool IsFullScreen
    {
        get => _isFullScreen;
        set => SetProperty(ref _isFullScreen, value);
    }
}
