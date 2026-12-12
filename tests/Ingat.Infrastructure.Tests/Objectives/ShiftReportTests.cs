using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Objectives;

public class ShiftReportTests
{
    private sealed record Setup(LogisticsRunService Run, TicketService Tickets, ThreatLog Threats,
        ShiftObjectivesService Objectives);

    private static Setup Create()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var tickets = new TicketService(new InMemoryTicketSeed(), 11);
        var threats = new ThreatLog();
        var objectives = new ShiftObjectivesService(run, tickets, threats);
        objectives.StartRun("kel");
        return new Setup(run, tickets, threats, objectives);
    }

    private static void FinishTheShift(Setup s)
    {
        var seed = new InMemoryTicketSeed();
        foreach (var ticket in s.Tickets.GetTickets(1))
        {
            var source = seed.Tickets.First(t => t.Id == ticket.Id);
            s.Tickets.Answer(1, ticket.Id, source.Options.ToList().FindIndex(o => o.IsCorrect));
        }
        foreach (var order in s.Run.GetOrders().Where(o => o.CanDecide)) s.Run.Decide(order.Id, true);
        Assert.NotNull(s.Objectives.GenerateReport());
        Assert.NotNull(s.Run.EndShift());
    }

    [Fact]
    public void TheTutorialReport_IsMarkedAsTheTutorial_AndNamesTheAdmin()
    {
        var s = Create();
        FinishTheShift(s);
        var report = s.Objectives.BuildShiftReport()!;

        Assert.True(report.IsTutorial);
        Assert.False(report.IsFinalShift);
        Assert.Equal("0 (Tutorial)", report.ShiftText);
        Assert.Equal("kel", report.PreparedBy);
    }

    [Fact]
    public void TheReport_ListsCompletedWorkObjectives_AfterDailyReportAndShiftEnd()
    {
        var s = Create();
        FinishTheShift(s);
        var report = s.Objectives.BuildShiftReport()!;

        Assert.True(s.Objectives.HasReport);
        Assert.Contains(report.ObjectivesCompleted, o => o.Title == "Create secure admin credentials" && o.CounterText == "[1/1]");
        Assert.Contains(report.ObjectivesCompleted, o => o.Title == "Check orders");
        Assert.DoesNotContain(report.ObjectivesCompleted, o => o.Title == "Generate daily report");
    }

    [Fact]
    public void SuspiciousOrdersThatWereAccepted_AreCountedAsThreatsThatGotThrough()
    {
        var s = Create();
        FinishTheShift(s);
        var report = s.Objectives.BuildShiftReport()!;

        Assert.Equal(s.Run.OrderThreats(1).Accepted, report.ThreatsGotThrough);
        Assert.Equal(report.ThreatsGotThrough == 0, report.AllClear);
    }

    [Fact]
    public void TheScore_NeverExceedsTheMaximum_AndTheStarsAreZeroToThree()
    {
        var s = Create();
        FinishTheShift(s);
        var report = s.Objectives.BuildShiftReport()!;

        Assert.True(report.TotalScore <= report.MaxScore);
        Assert.InRange(report.Stars, 0, 3);
    }

    [Fact]
    public void AFakeDownloadThatWasAvoided_CountsAsThwarted_AndGivesFeedback()
    {
        var s = Create();
        s.Threats.Record(1, "Fake download", accepted: false);
        FinishTheShift(s);
        var report = s.Objectives.BuildShiftReport()!;

        Assert.Contains(report.Tips, t => t.Title == "Fake update prompt");
        Assert.True(report.AttemptsThwarted >= 1);
    }

    [Fact]
    public void ThereAreAtMostThreeTips()
    {
        var s = Create();
        s.Threats.Record(1, "Fake download", accepted: true);
        FinishTheShift(s);

        Assert.True(s.Objectives.BuildShiftReport()!.Tips.Count <= 3);
    }
}