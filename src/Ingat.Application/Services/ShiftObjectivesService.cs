using Ingat.Application.DTOs;
using Ingat.Domain.Enums;

namespace Ingat.Application.Services;

/// <summary>
/// The shift's objective list and the daily report. Progress is read from the other services, so it can never disagree
/// with what the player actually did. The report is available once the other objectives are done.
/// </summary>
public sealed class ShiftObjectivesService
{
    private readonly LogisticsRunService _logistics;
    private readonly TicketService _tickets;
    private readonly ThreatLog _threats;
    private readonly MailboxService? _mailbox;
    private readonly Dictionary<int, DailyReportDto> _reports = new();
    private string _adminUsername = "";
    private int? _objectivesEmailOpenedShift;
    private int? _loggedOutShift;

    public ShiftObjectivesService(LogisticsRunService logistics, TicketService tickets, ThreatLog threats,
        MailboxService? mailbox = null)
    {
        _logistics = logistics;
        _tickets = tickets;
        _threats = threats;
        _mailbox = mailbox;
        _logistics.Changed += () => Changed?.Invoke();
        _tickets.Changed += () => Changed?.Invoke();
        if (_mailbox is not null) _mailbox.Changed += () => Changed?.Invoke();
    }

    public event Action? Changed;

    public int CurrentShift => _logistics.CurrentShift;

    /// <summary>The first shift of a run is the tutorial.</summary>
    public bool IsTutorial => _logistics.CurrentShift == 1;

    /// <summary>Report numbering: the tutorial is shift 0, the shifts after it are 1, 2, ...</summary>
    public static string ShiftText(int runShift) => runShift <= 1 ? "0 (Tutorial)" : (runShift - 1).ToString();

    public string AdminUsername => _adminUsername;

    /// <summary>True while the shift is still being worked (the End shift button only makes sense then).</summary>
    public bool IsShiftInProgress => _logistics.Phase == RunPhase.Working;

    public bool AreObjectivesUnlocked => _mailbox is null || _objectivesEmailOpenedShift == CurrentShift;

    public IReadOnlyList<string> ObjectiveEmailLines => BuildObjectives()
        .Select(objective => $"{(objective.IsComplete ? "[x]" : "[ ]")} {objective.Title} {objective.CounterText}")
        .ToList();

    /// <summary>Starts a new run for this admin (called at login). The admin account already exists at that point.</summary>
    public void StartRun(string adminUsername)
    {
        _adminUsername = adminUsername;
        _reports.Clear();
        _objectivesEmailOpenedShift = null;
        _loggedOutShift = null;
        _threats.Reset();
        _tickets.Reset();
        Changed?.Invoke();
    }

    public IReadOnlyList<ObjectiveDto> Objectives
    {
        get
        {
            return AreObjectivesUnlocked ? BuildObjectives() : Array.Empty<ObjectiveDto>();
        }
    }

    /// <summary>The player logged out during the current shift (the last objective of the shift).</summary>
    public void MarkLoggedOut()
    {
        if (_loggedOutShift == CurrentShift) return;

        _loggedOutShift = CurrentShift;
        Changed?.Invoke();
    }

    public void MarkObjectivesEmailOpened()
    {
        if (AreObjectivesUnlocked) return;

        _objectivesEmailOpenedShift = CurrentShift;
        Changed?.Invoke();
    }

    public void RecordThreat(string source, bool accepted)
    {
        _threats.Record(CurrentShift, source, accepted);
        Changed?.Invoke();
    }

    public RunSnapshot Capture() => new(_logistics.Capture(), _tickets.Capture(), _threats.Capture(),
        _mailbox?.Capture(), new Dictionary<int, DailyReportDto>(_reports), _objectivesEmailOpenedShift);

    public void Restore(RunSnapshot saved)
    {
        _logistics.Restore(saved.Logistics);
        if (saved.Mail is not null) _mailbox?.Restore(saved.Mail);
        _tickets.Restore(saved.Tickets);
        _threats.Restore(saved.Threats);
        _reports.Clear();
        foreach (var (shift, report) in saved.Reports) _reports[shift] = report;
        _objectivesEmailOpenedShift = saved.ObjectivesEmailOpenedShift;
        _loggedOutShift = null;

        _logistics.NotifyChanged();
        _tickets.NotifyChanged();
        _mailbox?.NotifyChanged();
    }

    private IReadOnlyList<ObjectiveDto> BuildObjectives()
    {
        int shift = CurrentShift;
        var list = new List<ObjectiveDto>();

        if (IsTutorial)
            list.Add(new ObjectiveDto(ObjectiveKind.AdminCredentials, "Create secure admin credentials",
                _adminUsername.Length > 0 ? 1 : 0, 1));

        if (_mailbox is not null)
        {
            int mailCount = _mailbox.CountForShift(shift);
            int processedMailCount = _mailbox.ProcessedCount(shift);
            list.Add(new ObjectiveDto(ObjectiveKind.CheckMails, "Check mails", processedMailCount, mailCount));
        }
        list.Add(new ObjectiveDto(ObjectiveKind.Tickets, "Resolve tickets", _tickets.Resolved(shift), _tickets.Total(shift)));

        var orders = _logistics.OrderProgress();
        list.Add(new ObjectiveDto(ObjectiveKind.Orders, "Check orders", orders.Done, orders.Total));

        list.Add(new ObjectiveDto(ObjectiveKind.DailyReport, "Generate daily report",
            _reports.ContainsKey(shift) ? 1 : 0, 1));

        // The shift ends and the player logs out after everything else is done
        list.Add(new ObjectiveDto(ObjectiveKind.EndShift, "End shift",
            _logistics.Phase == RunPhase.Working ? 0 : 1, 1));
        list.Add(new ObjectiveDto(ObjectiveKind.Logout, "Log out",
            _loggedOutShift == shift ? 1 : 0, 1));
        return list;
    }

    // The report, ending the shift and logging out come after the work, so they never block the report
    private static bool IsWork(ObjectiveDto o) =>
        o.Kind is not (ObjectiveKind.DailyReport or ObjectiveKind.EndShift or ObjectiveKind.Logout);

    /// <summary>True when every work objective (mails, tickets, orders) is complete.</summary>
    public bool IsReportReady => AreObjectivesUnlocked && BuildObjectives().Where(IsWork).All(o => o.IsComplete);

    public bool HasReport => _reports.ContainsKey(_logistics.CurrentShift);
    public DailyReportDto? CurrentReport =>
        _reports.TryGetValue(_logistics.CurrentShift, out var r) ? WithTotals(r, _logistics.CurrentShift) : null;

    public RunSummaryDto? FinalSummary => _logistics.Phase == RunPhase.Complete ? _logistics.Summary : null;

    /// <summary>Builds the report for the current shift. Returns null until the other objectives are done.</summary>
    public DailyReportDto? GenerateReport()
    {
        int shift = _logistics.CurrentShift;
        if (_reports.TryGetValue(shift, out var existing)) return WithTotals(existing, shift);
        if (!IsReportReady) return null;

        var objectives = Objectives;
        var completed = objectives
            .Where(o => IsWork(o) && o.IsComplete)
            .Select(o => $"{o.Title} {o.CounterText}").ToList();

        var report = WithTotals(new DailyReportDto(ShiftText(shift), completed, 0, 0, 0, 0, _adminUsername), shift);
        _reports[shift] = report;
        Changed?.Invoke();
        return report;
    }

    private DailyReportDto WithTotals(DailyReportDto report, int shift)
    {
        int thwarted = ThreatsThwarted(shift);
        return report with
        {
            AttemptsThwarted = thwarted,
            TotalThreats = thwarted + ThreatsGotThrough(shift),
            TotalScore = Score(shift),
            MaxScore = MaxScore(shift)
        };
    }

    private int Score(int shift) =>
        _tickets.Points(shift) + _logistics.PreviewShiftPoints() + (_mailbox?.Points(shift) ?? 0);

    private int MaxScore(int shift) =>
        _tickets.Total(shift) * 2 + _logistics.PreviewShiftMaxPoints() + (_mailbox is null ? 0
            : _mailbox.GetAll().Where(m => m.Shift == shift).Sum(m => m.Category == MailCategory.Phishing ? 2 : 1));

    private const string FakeDownloadSource = "Fake download";

    private IEnumerable<MailDtoLite> PhishingMails(int shift) =>
        _mailbox is null
            ? Enumerable.Empty<MailDtoLite>()
            : _mailbox.GetAll().Where(m => m.Shift == shift && m.Category == MailCategory.Phishing)
                .Select(m => new MailDtoLite(m.Action != MailAction.None, m.LinkClicked));

    private readonly record struct MailDtoLite(bool Processed, bool LinkClicked);

    private int ThreatsGotThrough(int shift) =>
        _logistics.OrderThreats(shift).Accepted + _threats.Accepted(shift) + PhishingMails(shift).Count(m => m.LinkClicked);

    private int ThreatsThwarted(int shift)
    {
        var orders = _logistics.OrderThreats(shift);
        return (orders.Total - orders.Accepted)
            + (_threats.Total(shift) - _threats.Accepted(shift))
            + PhishingMails(shift).Count(m => m.Processed && !m.LinkClicked);
    }

    public ShiftReportDto? BuildShiftReport()
    {
        if (!HasReport || _logistics.Phase != RunPhase.ReviewingResults) return null;

        int shift = _logistics.CurrentShift;
        var completed = BuildObjectives()
            .Where(o => IsWork(o) && o.IsComplete)
            .Select(o => new ReportObjectiveDto(o.Title, o.CounterText)).ToList();
        int score = Score(shift);
        int max = MaxScore(shift);
        int gotThrough = ThreatsGotThrough(shift);
        int stars = (gotThrough == 0 ? 1 : 0) + (score * 2 > max ? 1 : 0) + (gotThrough == 0 && score >= max ? 1 : 0);

        var tips = new List<CorrectiveTipDto>();
        if (_threats.Has(shift, FakeDownloadSource))
            tips.Add(new CorrectiveTipDto("Fake update prompt",
                "Close the prompt and install updates only through the official application or system settings."));
        if (PhishingMails(shift).Any())
            tips.Add(new CorrectiveTipDto("Suspicious mail",
                "Verify the sender and link domain before opening attachments or sharing credentials."));
        var mistake = _logistics.LastResult is { } last && last.Shift == shift
            ? last.Items.FirstOrDefault(i => i.HasCorrection)
            : null;
        if (mistake is not null) tips.Add(new CorrectiveTipDto(mistake.Label, mistake.Correction!));

        return new ShiftReportDto(
            shift, ShiftText(shift), IsTutorial, shift >= _logistics.LastShift, _adminUsername,
            ThreatsThwarted(shift), gotThrough, score, max, stars, completed, tips.Take(3).ToList());

    }
}
