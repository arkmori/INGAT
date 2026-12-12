namespace Ingat.Application.DTOs;

public enum ObjectiveKind { AdminCredentials, CheckMails, Tickets, Orders, DailyReport, EndShift, Logout }

/// <summary>One line of the objective list, for example "Resolve tickets [1/3]".</summary>
public sealed record ObjectiveDto(ObjectiveKind Kind, string Title, int Current, int Target)
{
    public bool IsComplete => Current >= Target;
    public string CounterText => $"[{Current}/{Target}]";
}

/// <summary>The daily report: shift, objectives completed, attempts thwarted, total score and who prepared it.</summary>
public sealed record DailyReportDto(
    string ShiftText,
    IReadOnlyList<string> ObjectivesCompleted,
    int AttemptsThwarted,
    int TotalThreats,
    int TotalScore,
    int MaxScore,
    string PreparedBy)
{
    public IReadOnlyList<string> ToLines()
    {
        var lines = new List<string> { $"SHIFT: {ShiftText}", "Objectives Completed:" };
        lines.AddRange(ObjectivesCompleted.Select(o => "  - " + o));
        lines.Add($"Threats Thwarted: {AttemptsThwarted}/{TotalThreats}");
        lines.Add($"Total score: {TotalScore}/{MaxScore}");
        lines.Add($"Prepared by: {PreparedBy}");
        return lines;
    }
}
