namespace Ingat.App.ViewModels;

public enum DesktopApp { ReadMe, HowToPlay, Start, RunHistory, About }

public sealed record DesktopAppDefinition(DesktopApp App, string Title, string IconFile)
{
    public string IconUri => $"avares://Ingat.App/Assets/Icons/{IconFile}";
}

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
