using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Game;

public class TicketsPageViewModelTests
{
    private static (TicketsPageViewModel Page, LogisticsRunService Logistics) Create()
    {
        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var tickets = new TicketService(new InMemoryTicketSeed(), 5);
        return (new TicketsPageViewModel(logistics, tickets), logistics);
    }

    [Fact]
    public void OpeningTheTicketPage_ShowsQueriesImmediately()
    {
        var (page, _) = Create();

        Assert.NotEmpty(page.Items);
        Assert.True(page.Items[0].IsOpen);
    }

    [Fact]
    public void AnsweringATicket_UpdatesItsStatus()
    {
        var (page, _) = Create();
        var item = page.Items[0];

        foreach (var option in item.Options)
        {
            if (!item.IsOpen) break;
            option.Command.Execute(null);
        }

        Assert.False(item.IsOpen);
    }
}
