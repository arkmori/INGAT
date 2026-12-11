using Ingat.Application.DTOs;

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
    private readonly Dictionary<int, DailyReportDto> _reports = new();
    private string _adminUsername = "";

    public ShiftObjectivesService(LogisticsRunService logistics, TicketService tickets, ThreatLog threats)
    {
        _logistics = logistics;
        _tickets = tickets;
        _threats = threats;
        _logistics.Changed += () => Changed?.Invoke();
        _tickets.Changed += () => Changed?.Invoke();
    }

    public event Action? Changed;

    public int CurrentShift => _logistics.CurrentShift;

    /// <summary>The first shift of a run is the tutorial.</summary>
    public bool IsTutorial => _logistics.CurrentShift == 1;

    /// <summary>Report numbering: the tutorial is shift 0, the shifts after it are 1, 2, ...</summary>
    public static string ShiftText(int runShift) => runShift <= 1 ? "0 (Tutorial)" : (runShift - 1).ToString();

    public string AdminUsername => _adminUsername;

    /// <summary>Starts a new run for this admin (called at login). The admin account already exists at that point.</summary>
    public void StartRun(string adminUsername)
    {
        _adminUsername = adminUsername;
        _reports.Clear();
        _threats.Reset();
        _tickets.Reset();
        Changed?.Invoke();
    }

    public IReadOnlyList<ObjectiveDto> Objectives
    {
        get
        {
            int shift = _logistics.CurrentShift;
            var list = new List<ObjectiveDto>();

            if (IsTutorial)
                list.Add(new ObjectiveDto(ObjectiveKind.AdminCredentials, "Create secure admin credentials",
                    _adminUsername.Length > 0 ? 1 : 0, 1));

            list.Add(new ObjectiveDto(ObjectiveKind.Tickets, "Resolve tickets", _tickets.Resolved(shift), _tickets.Total(shift)));

            var orders = _logistics.OrderProgress();
            list.Add(new ObjectiveDto(ObjectiveKind.Orders, "Check orders", orders.Done, orders.Total));

            list.Add(new ObjectiveDto(ObjectiveKind.DailyReport, "Generate daily report",
                _reports.ContainsKey(shift) ? 1 : 0, 1));
            return list;
        }
    }

    /// <summary>True when every objective except the report is complete.</summary>
    public bool IsReportReady => Objectives.Where(o => o.Kind != ObjectiveKind.DailyReport).All(o => o.IsComplete);

    public bool HasReport => _reports.ContainsKey(_logistics.CurrentShift);
    public DailyReportDto? CurrentReport => _reports.TryGetValue(_logistics.CurrentShift, out var r) ? r : null;

    /// <summary>Builds the report for the current shift. Returns null until the other objectives are done.</summary>
    public DailyReportDto? GenerateReport()
    {
        int shift = _logistics.CurrentShift;
        if (_reports.TryGetValue(shift, out var existing)) return existing;
        if (!IsReportReady) return null;

        var objectives = Objectives;
        var completed = objectives
            .Where(o => o.Kind != ObjectiveKind.DailyReport && o.IsComplete)
            .Select(o => $"{o.Title} {o.CounterText}").ToList();

        var orderThreats = _logistics.OrderThreats(shift);
        int total = orderThreats.Total + _threats.Total(shift);
        int accepted = orderThreats.Accepted + _threats.Accepted(shift);

        int score = _tickets.Points(shift) + _logistics.PreviewShiftPoints();

        var report = new DailyReportDto(ShiftText(shift), completed, Math.Max(0, total - accepted), score, _adminUsername);
        _reports[shift] = report;
        Changed?.Invoke();
        return report;
    }
}
