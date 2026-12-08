namespace Ingat.App.ViewModels.Desktop;

/// <summary>The fixed list of desktop shortcuts, in display order.</summary>
public static class DesktopApps
{
    public static IReadOnlyList<DesktopAppDefinition> All { get; } = new[]
    {
        new DesktopAppDefinition(DesktopApp.ReadMe, "Read me", "readme.png"),
        new DesktopAppDefinition(DesktopApp.HowToPlay, "How to play", "manual.png"),
        new DesktopAppDefinition(DesktopApp.Start, "Start INGAT", "start.png"),
        new DesktopAppDefinition(DesktopApp.RunHistory, "Run History", "history.png"),
        new DesktopAppDefinition(DesktopApp.About, "About", "about.png"),
    };
}
