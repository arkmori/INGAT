using System.Collections.ObjectModel;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Windows;

public sealed record RunHistoryShiftViewModel(string Label, string Score, string Decisions);

public sealed class RunHistoryEntryViewModel
{
    public RunHistoryEntryViewModel(CompletedRunRecord run)
    {
        PlayerAndDate = $"{run.PlayerName}  ·  {run.CompletedAtUtc.ToLocalTime():g}";
        Score = $"{run.Points} / {run.MaxPoints} points";
        Shifts = run.Shifts.Select(shift => new RunHistoryShiftViewModel(
            $"Shift {shift.Label}",
            $"{shift.Points} / {shift.MaxPoints}",
            $"{shift.Stars} / 3 stars  ·  {shift.AttemptsThwarted} threats stopped  ·  {shift.ThreatsGotThrough} got through")).ToList();
    }

    public string PlayerAndDate { get; }
    public string Score { get; }
    public IReadOnlyList<RunHistoryShiftViewModel> Shifts { get; }
}

public sealed class RunHistoryViewModel : ViewModelBase, IDisposable
{
    private readonly RunHistoryService? _history;

    public RunHistoryViewModel(RunHistoryService? history)
    {
        _history = history;
        Runs = new ObservableCollection<RunHistoryEntryViewModel>();
        if (_history is not null) _history.Changed += OnHistoryChanged;
        Refresh();
    }

    public ObservableCollection<RunHistoryEntryViewModel> Runs { get; }
    public bool HasRuns => Runs.Count > 0;
    public string EmptyText => "No completed runs yet. Complete all shifts in a run and it will appear here.";

    public void Refresh()
    {
        Runs.Clear();
        if (_history is not null)
            foreach (var run in _history.Runs) Runs.Add(new RunHistoryEntryViewModel(run));
        OnPropertyChanged(nameof(HasRuns));
    }

    public void Dispose()
    {
        if (_history is not null) _history.Changed -= OnHistoryChanged;
    }

    private void OnHistoryChanged() => Refresh();
}
