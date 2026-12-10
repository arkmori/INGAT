namespace Ingat.App.ViewModels.Desktop;

/// <summary>The desktop shortcuts in display order, plus apps that have no desktop icon.</summary>
public static class DesktopApps
{
    public static IReadOnlyList<DesktopAppDefinition> All { get; } = new[]
    {
        new DesktopAppDefinition(DesktopApp.Play, "Browser", "start.png"),
        new DesktopAppDefinition(DesktopApp.Settings, "Settings", "settings.png"),
        new DesktopAppDefinition(DesktopApp.About, "About", "about.png"),
        new DesktopAppDefinition(DesktopApp.RunHistory, "History", "history.png"),
    };

    // Opened from inside other windows, not from the desktop
    private static IReadOnlyList<DesktopAppDefinition> Hidden { get; } = new[]
    {
        new DesktopAppDefinition(DesktopApp.HowToPlay, "How to play", "manual.png"),
    };

    public static DesktopAppDefinition Get(DesktopApp app) =>
        All.Concat(Hidden).First(d => d.App == app);
}