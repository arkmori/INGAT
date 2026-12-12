using System.Text.Json;
using Ingat.Application.DTOs;

namespace Ingat.App.Services;

public sealed record SavedProgress(RunSnapshot Run, List<CompletedRunShift> Shifts);

/// <summary>Keeps each account's unfinished run in the user's local INGAT data folder.</summary>
public sealed class RunProgressStore
{
    private readonly string _folder;

    public RunProgressStore() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "INGAT", "progress")) { }

    public RunProgressStore(string folder) => _folder = folder;

    public SavedProgress? Load(Guid accountId)
    {
        try
        {
            var path = PathFor(accountId);
            return File.Exists(path) ? JsonSerializer.Deserialize<SavedProgress>(File.ReadAllText(path)) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Save(Guid accountId, SavedProgress progress)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            var temp = PathFor(accountId) + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(progress));
            File.Move(temp, PathFor(accountId), overwrite: true);
        }
        catch (Exception)
        {
            // A failed save must not block logging out.
        }
    }

    public void Delete(Guid accountId)
    {
        try
        {
            File.Delete(PathFor(accountId));
        }
        catch (Exception)
        {
            // Nothing saved, or the file is locked.
        }
    }

    private string PathFor(Guid accountId) => Path.Combine(_folder, $"{accountId:N}.json");
}
