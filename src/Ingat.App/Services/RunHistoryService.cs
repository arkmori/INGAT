using System.Text.Json;
using Ingat.Application.DTOs;

namespace Ingat.App.Services;

public sealed record CompletedRunShift(
    int Shift,
    string Label,
    int Points,
    int MaxPoints,
    int Stars,
    int AttemptsThwarted,
    int ThreatsGotThrough,
    bool IsFinalShift);

public sealed record CompletedRunRecord(
    Guid RunId,
    string PlayerName,
    DateTime CompletedAtUtc,
    int Points,
    int MaxPoints,
    IReadOnlyList<CompletedRunShift> Shifts);

/// <summary>Stores completed runs in the user's local INGAT data folder.</summary>
public sealed class RunHistoryService
{
    private readonly string _path;
    private readonly List<CompletedRunRecord> _runs;
    private readonly Dictionary<Guid, List<CompletedRunShift>> _activeRuns = new();

    public RunHistoryService() : this(DefaultPath()) { }

    public RunHistoryService(string path)
    {
        _path = path;
        _runs = Load(path);
    }

    public event Action? Changed;
    public IReadOnlyList<CompletedRunRecord> Runs => _runs.ToList();

    public void RecordShift(Guid runId, ShiftReportDto report)
    {
        if (runId == Guid.Empty || _runs.Any(r => r.RunId == runId)) return;

        if (!_activeRuns.TryGetValue(runId, out var shifts))
            _activeRuns[runId] = shifts = new List<CompletedRunShift>();
        shifts.RemoveAll(shift => shift.Shift == report.RunShift);
        shifts.Add(new CompletedRunShift(report.RunShift, report.ShiftText, report.TotalScore, report.MaxScore,
            report.Stars, report.AttemptsThwarted, report.ThreatsGotThrough, report.IsFinalShift));
    }

    public List<CompletedRunShift> ActiveShifts(Guid runId) =>
        _activeRuns.TryGetValue(runId, out var shifts) ? shifts.ToList() : new();

    public void RestoreShifts(Guid runId, List<CompletedRunShift> shifts)
    {
        if (shifts.Count > 0) _activeRuns[runId] = shifts.ToList();
    }

    public bool CompleteRun(Guid runId, string playerName)
    {
        if (runId == Guid.Empty || _runs.Any(r => r.RunId == runId) ||
            !_activeRuns.TryGetValue(runId, out var shifts) || shifts.Count == 0 || !shifts.Any(s => s.IsFinalShift))
            return false;

        _runs.Insert(0, new CompletedRunRecord(runId, playerName, DateTime.UtcNow,
            shifts.Sum(s => s.Points), shifts.Sum(s => s.MaxPoints), shifts.OrderBy(s => s.Shift).ToList()));
        _activeRuns.Remove(runId);
        if (_runs.Count > 100) _runs.RemoveRange(100, _runs.Count - 100);
        Save();
        Changed?.Invoke();
        return true;
    }

    private static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "INGAT", "run_history.json");

    private static List<CompletedRunRecord> Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new List<CompletedRunRecord>();
            return JsonSerializer.Deserialize<List<CompletedRunRecord>>(File.ReadAllText(path)) ?? new();
        }
        catch (Exception)
        {
            return new List<CompletedRunRecord>();
        }
    }

    private void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_runs));
            File.Move(temp, _path, overwrite: true);
        }
        catch (Exception)
        {
            // A history write failure should not interrupt a completed run.
        }
    }
}
