using System.Windows.Input;
using Ingat.Application.DTOs;

namespace Ingat.App.ViewModels.Windows;

public sealed record StarItem(bool IsEarned);

public sealed class ShiftReportViewModel : ViewModelBase
{
    private readonly ShiftReportDto _report;

    public ShiftReportViewModel(ShiftReportDto report, Action viewResult, Action nextShift)
    {
        _report = report;
        Stars = Enumerable.Range(1, 3).Select(i => new StarItem(i <= report.Stars)).ToList();

        ViewResultCommand = new RelayCommand(() =>
        {
            Close?.Invoke();
            viewResult();
        });
        NextShiftCommand = new RelayCommand(() =>
        {
            Close?.Invoke();
            nextShift();
        });
    }

    /// <summary>Set by whoever opened the window; closes it.</summary>
    public Action? Close { get; set; }

    public ICommand ViewResultCommand { get; }
    public ICommand NextShiftCommand { get; }

    public bool AllClear => _report.AllClear;
    public string BannerStatus => AllClear ? "SECURITY STATUS: ALL CLEAR" : "SECURITY STATUS: THREATS GOT THROUGH";

    private string PlayerName => _report.PreparedBy.Length == 0
        ? "agent"
        : char.ToUpperInvariant(_report.PreparedBy[0]) + _report.PreparedBy[1..];

    public string Greeting => AllClear
        ? $"You kept the community safe today, {PlayerName}."
        : $"Some threats got through today, {PlayerName}. Read the feedback below.";

    public string RatingHeader => _report.IsTutorial
        ? "SHIFT 0 \u2014 TUTORIAL RATING"
        : $"SHIFT {_report.ShiftText} RATING";

    public IReadOnlyList<StarItem> Stars { get; }

    public string RatingTitle => _report.Stars switch
    {
        3 => "EXCELLENT WORK!",
        2 => "GOOD JOB!",
        _ => "KEEP PRACTISING!"
    };

    public string RatingText => AllClear
        ? "Fast thinking. Safe decisions. Zero threats got through."
        : $"{_report.ThreatsGotThrough} {(_report.ThreatsGotThrough == 1 ? "threat" : "threats")} got through. Check the corrective feedback before the next shift.";

    public string ShiftText => _report.ShiftText;
    public string AttemptsThwarted => $"{_report.AttemptsThwarted}/{_report.TotalThreats}";
    public string TotalScore => $"{_report.TotalScore}/{_report.MaxScore}";
    public string PreparedBy => _report.PreparedBy;

    public IReadOnlyList<ReportObjectiveDto> Objectives => _report.ObjectivesCompleted;

    public IReadOnlyList<CorrectiveTipDto> Tips => _report.Tips;
    public bool HasTips => _report.Tips.Count > 0;

    public string ViewResultText => _report.IsTutorial ? "VIEW TUTORIAL RESULT" : "VIEW SHIFT RESULT";
    public string NextText => _report.IsFinalShift ? "SEE FINAL SCORE \u2192" : "NEXT SHIFT \u2192";
}
