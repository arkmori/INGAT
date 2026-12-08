namespace Ingat.App.ViewModels.Desktop;

public sealed record DesktopAppDefinition(DesktopApp App, string Title, string IconFile)
{
    public string IconUri => $"avares://Ingat.App/Assets/Icons/{IconFile}";
}
