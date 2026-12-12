namespace Ingat.Application.DTOs;

public sealed record ReportObjectiveDto(string Title, string CounterText);

public sealed record CorrectiveTipDto(string Title, string Text);

/// <summary>Everything the "Shift Report" window shows when a shift (or the tutorial) ends.</summary>
public sealed record ShiftReportDto(
    int RunShift,
    string ShiftText,
    bool IsTutorial,
    bool IsFinalShift,
    string PreparedBy,
    int AttemptsThwarted,
    int ThreatsGotThrough,
    int TotalScore,
    int MaxScore,
    int Stars,
    IReadOnlyList<ReportObjectiveDto> ObjectivesCompleted,
    IReadOnlyList<CorrectiveTipDto> Tips)
{
    public bool AllClear => ThreatsGotThrough == 0;
    public int TotalThreats => AttemptsThwarted + ThreatsGotThrough;
}
