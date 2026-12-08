using Ingat.App.Services;

namespace Ingat.App.Tests.TestDoubles;

public sealed class InMemoryDesktopLayoutStore : IDesktopLayoutStore
{
    public Dictionary<string, IconPosition> Saved { get; set; } = new();
    public int SaveCount { get; private set; }

    public IReadOnlyDictionary<string, IconPosition> Load() => new Dictionary<string, IconPosition>(Saved);

    public void Save(IReadOnlyDictionary<string, IconPosition> positions)
    {
        Saved = new Dictionary<string, IconPosition>(positions);
        SaveCount++;
    }
}