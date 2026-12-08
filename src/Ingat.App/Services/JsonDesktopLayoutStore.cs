using System.Text.Json;

namespace Ingat.App.Services;

/// <summary>Stores icon positions as JSON in %LOCALAPPDATA%\INGAT\desktop_layout.json.</summary>
public sealed class JsonDesktopLayoutStore : IDesktopLayoutStore
{
    private readonly string _path;

    public JsonDesktopLayoutStore() : this(DefaultPath()) { }

    public JsonDesktopLayoutStore(string path) => _path = path;

    private static string DefaultPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "INGAT", "desktop_layout.json");

    public IReadOnlyDictionary<string, IconPosition> Load()
    {
        try
        {
            if (!File.Exists(_path)) return new Dictionary<string, IconPosition>();
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<Dictionary<string, IconPosition>>(json)
                   ?? new Dictionary<string, IconPosition>();
        }
        catch (Exception)
        {
            // A missing or corrupt layout file just means default positions
            return new Dictionary<string, IconPosition>();
        }
    }

    public void Save(IReadOnlyDictionary<string, IconPosition> positions)
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            // Write to a temp file first so a crash never leaves a half-written layout
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(positions));
            File.Move(temp, _path, overwrite: true);
        }
        catch (Exception)
        {
            // Layout is cosmetic, so a failed save is ignored
        }
    }
}