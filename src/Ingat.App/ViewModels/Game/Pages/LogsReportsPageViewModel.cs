using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Tutorial;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>Logs and Reports: generates the shift's daily report once the other objectives are done.</summary>
public sealed class LogsReportsPageViewModel : PageViewModelBase, IDisposable
{
    private readonly ShiftObjectivesService _objectives;
    private readonly ISoundEffects _sfx;
    private readonly ITutorialEvents _tutorial;

    public LogsReportsPageViewModel(ShiftObjectivesService objectives, ISoundEffects? sfx = null,
        ITutorialEvents? tutorial = null)
        : base("Logs and Reports")
    {
        _objectives = objectives;
        _sfx = sfx ?? new NullSoundEffects();
        _tutorial = tutorial ?? NullTutorialEvents.Instance;
        GenerateReportCommand = new RelayCommand(_ => Generate(), _ => CanGenerate);
        _objectives.Changed += OnChanged;
    }

    public ICommand GenerateReportCommand { get; }

    public bool HasReport => _objectives.HasReport;
    public bool CanGenerate => _objectives.IsReportReady && !_objectives.HasReport;
    public bool IsLocked => !_objectives.IsReportReady && !_objectives.HasReport;

    public string LockedText => _objectives.AreObjectivesUnlocked
        ? "Finish the other objectives on the Home page to unlock the daily report."
        : "Open the Daily Objective email in the Emails tab to unlock the shift objectives.";

    public IReadOnlyList<string> ReportLines
    {
        get
        {
            var lines = new List<string>(_objectives.CurrentReport?.ToLines() ?? Array.Empty<string>());
            if (_objectives.FinalSummary is { } final)
            {
                lines.Add($"Week complete. Final score: {final.Points}/{final.MaxPoints}");
                lines.AddRange(final.Shifts.Select(s => $"  Shift {s.Shift}: {s.Points}/{s.MaxPoints}"));
                lines.Add("Log out and log in again to start a new run.");
            }
            return lines;
        }
    }

    public override void Refresh() => OnChanged();

    public void Dispose() => _objectives.Changed -= OnChanged;

    private void Generate()
    {
        // Generating a report is not a right-or-wrong choice, so it makes no feedback sound
        if (_objectives.GenerateReport() is not null)
            _tutorial.Report(TutorialEvent.DailyReportGenerated);
    }

    private void OnChanged()
    {
        OnPropertyChanged(nameof(HasReport));
        OnPropertyChanged(nameof(CanGenerate));
        OnPropertyChanged(nameof(IsLocked));
        OnPropertyChanged(nameof(LockedText));
        OnPropertyChanged(nameof(ReportLines));
        (GenerateReportCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
