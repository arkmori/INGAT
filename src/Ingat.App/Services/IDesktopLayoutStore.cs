namespace Ingat.App.Services;

public sealed record IconPosition(double X, double Y);

/// <summary>Loads and saves desktop icon positions, keyed by app name.</summary>
public interface IDesktopLayoutStore
{
    IReadOnlyDictionary<string, IconPosition> Load();
    void Save(IReadOnlyDictionary<string, IconPosition> positions);
}