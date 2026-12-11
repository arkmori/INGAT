using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Objectives;

public class ShiftObjectivesServiceTests
{
    private sealed record Setup(
        LogisticsRunService Logistics, TicketService Tickets, ThreatLog Threats, ShiftObjectivesService Objectives);

    private static Setup Create()
    {
        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var tickets = new TicketService(new InMemoryTicketSeed(), 11);
        var threats = new ThreatLog();
        var objectives = new ShiftObjectivesService(logistics, tickets, threats);
        objectives.StartRun("admin1");
        return new Setup(logistics, tickets, threats, objectives);
    }

    private static void CompleteEverything(Setup s)
    {
        // Every shift draws one to five tickets, so answer all of them
        foreach (var ticket in s.Tickets.GetTickets(1))
        {
            var seed = new InMemoryTicketSeed().Tickets.First(t => t.Id == ticket.Id);
            s.Tickets.Answer(1, ticket.Id, seed.Options.ToList().FindIndex(o => o.IsCorrect));
        }

        foreach (var order in s.Logistics.GetOrders().Where(o => o.CanDecide)) s.Logistics.Decide(order.Id, true);
    }

    [Fact]
    public void TutorialShift_ListsAllObjectives_WithTheAdminAccountAlreadyDone()
    {
        var s = Create();

        var list = s.Objectives.Objectives;

        Assert.Equal(
            new[]
            {
                ObjectiveKind.AdminCredentials, ObjectiveKind.Tickets, ObjectiveKind.Orders, ObjectiveKind.DailyReport,
                ObjectiveKind.EndShift, ObjectiveKind.Logout
            },
            list.Select(o => o.Kind));
        Assert.True(list[0].IsComplete);
        Assert.False(s.Objectives.IsReportReady);
        Assert.Null(s.Objectives.GenerateReport());
    }

    [Fact]
    public void TheReport_UnlocksWhenTicketsAndOrdersAreDone()
    {
        var s = Create();

        CompleteEverything(s);

        Assert.True(s.Objectives.IsReportReady);
        Assert.NotNull(s.Objectives.GenerateReport());
        Assert.True(s.Objectives.Objectives.Single(o => o.Kind == ObjectiveKind.DailyReport).IsComplete);
    }

    [Fact]
    public void EndShiftAndLogout_AreTheLastObjectives_AndNeverBlockTheReport()
    {
        var s = Create();
        CompleteEverything(s);

        Assert.True(s.Objectives.IsReportReady);   // End shift and Log out are still open
        var report = s.Objectives.GenerateReport()!;

        Assert.DoesNotContain(report.ToLines(), line => line.Contains("End shift") || line.Contains("Log out"));
    }

    [Fact]
    public void EndShiftObjective_IsDoneOnceTheShiftIsEnded_AndLogoutOnceThePlayerLogsOut()
    {
        var s = Create();
        CompleteEverything(s);
        Assert.False(Objective(s, ObjectiveKind.EndShift).IsComplete);
        Assert.False(Objective(s, ObjectiveKind.Logout).IsComplete);

        s.Logistics.EndShift();
        Assert.True(Objective(s, ObjectiveKind.EndShift).IsComplete);
        Assert.False(Objective(s, ObjectiveKind.Logout).IsComplete);

        s.Objectives.MarkLoggedOut();
        Assert.True(Objective(s, ObjectiveKind.Logout).IsComplete);
    }

    [Fact]
    public void ANewRun_ClearsTheLogoutObjective()
    {
        var s = Create();
        s.Objectives.MarkLoggedOut();

        s.Objectives.StartRun("admin1");

        Assert.False(Objective(s, ObjectiveKind.Logout).IsComplete);
    }

    private static ObjectiveDto Objective(Setup s, ObjectiveKind kind) => s.Objectives.Objectives.Single(o => o.Kind == kind);

    [Fact]
    public void TheReport_CountsThwartedAttemptsAndNamesTheAdmin()
    {
        var s = Create();
        s.Threats.Record(1, "Fake download", accepted: false);
        s.Threats.Record(1, "Phishing mail", accepted: true);
        CompleteEverything(s);

        var report = s.Objectives.GenerateReport()!;

        Assert.Equal("0 (Tutorial)", report.ShiftText);
        Assert.Equal("admin1", report.PreparedBy);
        Assert.Equal(1, report.AttemptsThwarted);
        Assert.Contains("SHIFT: 0 (Tutorial)", report.ToLines());
        Assert.Contains("Prepared by: admin1", report.ToLines());
    }

    [Fact]
    public void LaterShifts_AreNumberedAfterTheTutorial()
    {
        Assert.Equal("0 (Tutorial)", ShiftObjectivesService.ShiftText(1));
        Assert.Equal("1", ShiftObjectivesService.ShiftText(2));
        Assert.Equal("4", ShiftObjectivesService.ShiftText(5));
    }

    [Fact]
    public void ThreatLog_CountsEachSourceOncePerShift()
    {
        var log = new ThreatLog();

        log.Record(1, "Fake download", accepted: false);
        log.Record(1, "Fake download", accepted: true);

        Assert.Equal(1, log.Total(1));
        Assert.Equal(0, log.Accepted(1));
    }
}
