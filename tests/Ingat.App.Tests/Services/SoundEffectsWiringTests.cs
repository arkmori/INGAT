using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Game;
using Ingat.App.ViewModels.Game.Pages;
using Ingat.App.Services;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Domain.Enums;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.Services;

public class SoundEffectsWiringTests
{
    private static void DecideEveryOrder(LogisticsRunService run)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList()) run.Decide(order.Id, true);
    }

    private static MainShellViewModel CreateShell(LogisticsRunService run, RecordingSoundEffects sfx, Action onLogout,
        IShiftCompletePresenter? shiftScreen = null)
    {
        var tickets = new TicketService(new InMemoryTicketSeed(), 5);
        var objectives = new ShiftObjectivesService(run, tickets, new ThreatLog());
        return new MainShellViewModel(new AccountDto(Guid.NewGuid(), "agent_one", true), run, objectives, tickets, sfx,
            shiftScreen ?? new NullShiftCompletePresenter(), onLogout);
    }

    // ---------- End shift ----------
    [Fact]
    public void EndingTheShift_DoesNotPlayTheShiftCompleteSound_OrShowTheScreen()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var sfx = new RecordingSoundEffects();
        var screen = new RecordingShiftCompletePresenter();
        var orders = new OrdersPageViewModel(run, sfx, screen);
        DecideEveryOrder(run);

        orders.EndShiftCommand.Execute(null);

        Assert.Empty(sfx.Played);
        Assert.Empty(screen.Shown);
        Assert.False(run.Phase == RunPhase.Working);
    }

    [Fact]
    public void StartingTheNextShift_BringsTheMusicBack()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var screen = new RecordingShiftCompletePresenter();
        var orders = new OrdersPageViewModel(run, new RecordingSoundEffects(), screen);
        DecideEveryOrder(run);
        orders.EndShiftCommand.Execute(null);

        orders.ContinueCommand.Execute(null);

        Assert.Equal(1, screen.MusicRestored);
    }

    [Fact]
    public void LoggingOut_BringsTheMusicBack()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var screen = new RecordingShiftCompletePresenter();
        var shell = CreateShell(run, new RecordingSoundEffects(), () => { }, screen);

        shell.LogoutCommand.Execute(null);

        Assert.Equal(1, screen.MusicRestored);
    }

    [Fact]
    public void TheEndShiftButton_RequiresOrdersAndDailyReport()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var tickets = new TicketService(new InMemoryTicketSeed(), 5);
        var objectives = new ShiftObjectivesService(run, tickets, new ThreatLog());
        objectives.StartRun("agent_one");
        var shell = new MainShellViewModel(new AccountDto(Guid.NewGuid(), "agent_one", true), run, objectives,
            tickets, new RecordingSoundEffects(), new NullShiftCompletePresenter(), () => { });
        Assert.True(shell.IsWorking);
        Assert.False(shell.EndShiftCommand.CanExecute(null));   // orders still pending

        DecideEveryOrder(run);
        Assert.False(shell.EndShiftCommand.CanExecute(null));
        var seed = new InMemoryTicketSeed();
        foreach (var ticket in tickets.GetTickets(1))
        {
            var source = seed.Tickets.First(t => t.Id == ticket.Id);
            tickets.Answer(1, ticket.Id, source.Options.ToList().FindIndex(o => o.IsCorrect));
        }
        Assert.NotNull(objectives.GenerateReport());
        Assert.True(shell.EndShiftCommand.CanExecute(null));

        shell.EndShiftCommand.Execute(null);
        Assert.False(shell.IsWorking);
    }

    [Fact]
    public void EndShift_WithOrdersStillPending_PlaysNothing()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var sfx = new RecordingSoundEffects();
        var orders = new OrdersPageViewModel(run, sfx);

        orders.EndShiftCommand.Execute(null);

        Assert.Empty(sfx.Played);
    }

    // ---------- Logout ----------
    [Fact]
    public void LoggingOutInTheMiddleOfAShift_PlaysPutDown()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var sfx = new RecordingSoundEffects();
        bool loggedOut = false;
        var shell = CreateShell(run, sfx, () => loggedOut = true);

        shell.LogoutCommand.Execute(null);

        Assert.True(loggedOut);
        Assert.Equal(new[] { "putdown" }, sfx.Played);
    }

    [Fact]
    public void LoggingOutAfterEndingTheShift_PlaysTheShiftCompleteSound_AndShowsTheScreen()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var sfx = new RecordingSoundEffects { ShiftCompleteLength = TimeSpan.FromSeconds(5) };
        var screen = new RecordingShiftCompletePresenter();
        bool loggedOut = false;
        var shell = CreateShell(run, sfx, () => loggedOut = true, screen);
        DecideEveryOrder(run);
        run.EndShift();

        shell.LogoutCommand.Execute(null);

        Assert.True(loggedOut);
        Assert.Equal(new[] { "shiftcomplete" }, sfx.Played);
        Assert.Equal(new[] { TimeSpan.FromSeconds(5) }, screen.Shown);
        Assert.Equal(new[] { true }, screen.RestoreAfter);
    }

    // ---------- Mail verdicts ----------
    private static (EmailViewModel Email, RecordingSoundEffects Sfx) OpenPhishingMail()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var mailbox = new MailboxService(new InMemoryMailTemplates(), run, () => 1);
        var sfx = new RecordingSoundEffects();
        var email = new EmailViewModel(new NoteService(), mailbox, null, sfx);

        var phishing = mailbox.GetAll().First(m => m.Category == MailCategory.Phishing);
        email.Folders.First(f => f.Name == phishing.Folder).SelectCommand.Execute(null);
        email.OpenMessageCommand.Execute(email.Messages.First(m => m.Id == phishing.Id));
        return (email, sfx);
    }

    [Fact]
    public void ReportingAPhishingMail_PlaysTheCorrectSound()
    {
        var (email, sfx) = OpenPhishingMail();

        email.ReportCommand.Execute(null);

        Assert.Equal(new[] { "correct" }, sfx.Played);
    }

    [Fact]
    public void DeletingAPhishingMail_PlaysTheWrongSound()
    {
        var (email, sfx) = OpenPhishingMail();

        email.DeleteCommand.Execute(null);

        Assert.Equal(new[] { "incorrect" }, sfx.Played);
    }

    [Fact]
    public void OpeningTheLinkOfAPhishingMail_PlaysTheWrongSound()
    {
        var (email, sfx) = OpenPhishingMail();
        if (!email.OpenLinkCommand.CanExecute(null)) return;   // this phishing mail has no link

        email.OpenLinkCommand.Execute(null);

        Assert.Equal(new[] { "incorrect" }, sfx.Played);
    }
}
