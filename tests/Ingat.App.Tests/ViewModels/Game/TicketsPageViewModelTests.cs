using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Game;

public class TicketsPageViewModelTests
{
    private static (TicketsPageViewModel Page, ThreatLog Threats, LogisticsRunService Logistics) Create()
    {
        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var threats = new ThreatLog();
        var tickets = new TicketService(new InMemoryTicketSeed(), 5);
        return (new TicketsPageViewModel(logistics, tickets, threats), threats, logistics);
    }

    [Fact]
    public void TutorialShift_StartsWithTheUpdatePrompt_AndNoTicketsYet()
    {
        var (page, _, _) = Create();

        Assert.True(page.IsUpdatePromptVisible);
        Assert.False(page.AreTicketsVisible);
    }

    [Fact]
    public void ClosingThePrompt_ShowsTheTickets_AndCountsAThwartedThreat()
    {
        var (page, threats, logistics) = Create();

        page.CloseUpdatePromptCommand.Execute(null);

        Assert.True(page.AreTicketsVisible);
        Assert.True(page.HasManagerMessage);
        Assert.Equal(1, threats.Total(logistics.CurrentShift));
        Assert.Equal(0, threats.Accepted(logistics.CurrentShift));
    }

    [Fact]
    public void FollowingTheLink_AndDownloading_CountsAnAcceptedThreat()
    {
        var (page, threats, logistics) = Create();

        page.OpenDownloadSiteCommand.Execute(null);
        Assert.True(page.IsDownloadSiteVisible);
        page.DownloadButtons[0].Command.Execute(null);

        Assert.True(page.AreTicketsVisible);
        Assert.Equal(1, threats.Accepted(logistics.CurrentShift));
    }

    [Fact]
    public void AnsweringATicket_UpdatesItsStatus()
    {
        var (page, _, _) = Create();
        page.CloseUpdatePromptCommand.Execute(null);
        var item = page.Items[0];
        Assert.True(item.IsOpen);

        // Every seeded ticket has at least one right answer; try them all until it closes
        foreach (var option in item.Options)
        {
            if (!item.IsOpen) break;
            option.Command.Execute(null);
        }

        Assert.False(item.IsOpen);
    }
}
