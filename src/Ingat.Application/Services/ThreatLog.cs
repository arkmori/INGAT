using Ingat.Application.DTOs;

namespace Ingat.Application.Services;

/// <summary>
/// Threat events that are not orders (a fake download prompt, a phishing mail, a phishing domain). The daily report counts
/// "attempts thwarted" as every threat event of the shift minus the ones the player let through.
/// </summary>
public sealed class ThreatLog
{
    private sealed record Entry(string Source, bool Accepted);

    private readonly Dictionary<int, List<Entry>> _byShift = new();

    public void Record(int shift, string source, bool accepted)
    {
        if (!_byShift.TryGetValue(shift, out var list)) _byShift[shift] = list = new List<Entry>();

        // One entry per source and shift: a prompt can only be answered once
        if (list.Any(e => e.Source == source)) return;
        list.Add(new Entry(source, accepted));
    }

    public bool Has(int shift, string source) => _byShift.TryGetValue(shift, out var l) && l.Any(e => e.Source == source);

    public int Total(int shift) => _byShift.TryGetValue(shift, out var l) ? l.Count : 0;
    public int Accepted(int shift) => _byShift.TryGetValue(shift, out var l) ? l.Count(e => e.Accepted) : 0;

    public void Reset() => _byShift.Clear();

    public List<SavedThreat> Capture() =>
        _byShift.SelectMany(p => p.Value.Select(e => new SavedThreat(p.Key, e.Source, e.Accepted))).ToList();

    public void Restore(IEnumerable<SavedThreat> saved)
    {
        _byShift.Clear();
        foreach (var t in saved) Record(t.Shift, t.Source, t.Accepted);
    }
}
