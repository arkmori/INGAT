using Ingat.App.Services;
using Ingat.App.Tests.Services;
using Ingat.App.ViewModels.Game;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.App.ViewModels.Windows;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Game;

public class ShiftReportFlowTests
{
    private sealed class RecordingReportPresenter : IShiftReportPresenter
    {
        public List<ShiftReportViewModel> Shown { get; } = new();
        public int Closed { get; private set; }

        public void Show(ShiftReportViewModel report) => Shown.Add(report);
        public void Close() => Closed++;
    }

    private static (MainShellViewModel Shell, LogisticsRunService Run, TicketService Tickets,
        ShiftObjectivesService Objectives, RecordingReportPresenter Report, RecordingShiftCompletePresenter Screen) Create()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var tickets = new TicketService(new InMemoryTicketSeed(), 5);
        var objectives = new ShiftObjectivesService(run, tickets, new ThreatLog());
        objectives.StartRun("kel");
        var report = new RecordingReportPresenter();
        var screen = new RecordingShiftCompletePresenter();
        var shell = new MainShellViewModel(new AccountDto(Guid.NewGuid(), "kel", true), run, objectives, tickets,
            new RecordingSoundEffects(), screen, () => { }, report);
        return (shell, run, tickets, objectives, report, screen);
    }

    private static void DecideEveryOrder(LogisticsRunService run)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList()) run.Decide(order.Id, true);
    }

    private static void GenerateDailyReport(LogisticsRunService run, TicketService tickets,
        ShiftObjectivesService objectives)
    {
        var seed = new InMemoryTicketSeed();
        foreach (var ticket in tickets.GetTickets(1))
        {
            var source = seed.Tickets.First(t => t.Id == ticket.Id);
            tickets.Answer(1, ticket.Id, source.Options.ToList().FindIndex(o => o.IsCorrect));
        }
        DecideEveryOrder(run);
        Assert.NotNull(objectives.GenerateReport());
    }

    [Fact]
    public void EndingTheShiftAndLoggingOut_ShowsTheReport()
    {
        var (shell, run, tickets, objectives, report, _) = Create();
        DecideEveryOrder(run);
        Assert.False(shell.EndShiftCommand.CanExecute(null));
        shell.EndShiftCommand.Execute(null);
        Assert.Equal(RunPhase.Working, run.Phase);
        Assert.Empty(report.Shown);

        GenerateDailyReport(run, tickets, objectives);
        Assert.True(shell.EndShiftCommand.CanExecute(null));
        shell.EndShiftCommand.Execute(null);
        Assert.Empty(report.Shown);
        shell.LogoutCommand.Execute(null);

        Assert.Single(report.Shown);
        Assert.Equal("SHIFT 0 \u2014 TUTORIAL RATING", report.Shown[0].RatingHeader);
    }

    [Fact]
    public void DecidingOrders_DoesNotShowTheReportBeforeTheShiftEnds()
    {
        var (shell, run, _, _, report, _) = Create();
        DecideEveryOrder(run);
        Assert.Empty(report.Shown);
        Assert.Equal(RunPhase.Working, run.Phase);
        Assert.False(shell.EndShiftCommand.CanExecute(null));
    }

    [Fact]
    public void ViewResult_OpensTheOrdersPage_WhereTheResultsAre()
    {
        var (shell, run, tickets, objectives, report, _) = Create();
        GenerateDailyReport(run, tickets, objectives);
        shell.EndShiftCommand.Execute(null);
        shell.LogoutCommand.Execute(null);

        report.Shown[0].ViewResultCommand.Execute(null);

        Assert.IsType<OrdersPageViewModel>(shell.CurrentPage);
        Assert.Equal(RunPhase.ReviewingResults, run.Phase);
    }

    [Fact]
    public void NextShift_StartsTheNextShift_AndLogsOutWithTheJingle()
    {
        var (shell, run, tickets, objectives, report, screen) = Create();
        GenerateDailyReport(run, tickets, objectives);
        shell.EndShiftCommand.Execute(null);
        shell.LogoutCommand.Execute(null);
        shell.NavItems[2].SelectCommand.Execute(null);

        report.Shown[0].NextShiftCommand.Execute(null);

        Assert.Equal(2, run.CurrentShift);
        Assert.Equal(RunPhase.Working, run.Phase);
        Assert.Single(screen.Shown);
        Assert.True(screen.RestoreAfter[0]);
    }

    [Fact]
    public void LoggingOutMidShift_ClosesTheReportWindow_WithoutShowingIt()
    {
        var (shell, _, _, _, report, _) = Create();

        shell.LogoutCommand.Execute(null);

        Assert.Empty(report.Shown);
        Assert.Equal(1, report.Closed);
    }
}
