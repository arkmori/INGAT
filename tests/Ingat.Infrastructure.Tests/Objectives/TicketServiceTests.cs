using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Objectives;

public class TicketServiceTests
{
    private static TicketService Create(int seed = 7) => new(new InMemoryTicketSeed(), seed);

    private static int Right(string id) =>
        new InMemoryTicketSeed().Tickets.First(t => t.Id == id).Options.ToList().FindIndex(o => o.IsCorrect);

    private static int Wrong(string id) =>
        new InMemoryTicketSeed().Tickets.First(t => t.Id == id).Options.ToList().FindIndex(o => !o.IsCorrect);

    [Fact]
    public void TicketCount_GrowsFromOneToThree()
    {
        Assert.Equal(1, TicketService.TicketCountForShift(1));
        Assert.Equal(1, TicketService.TicketCountForShift(2));
        Assert.Equal(2, TicketService.TicketCountForShift(3));
        Assert.Equal(2, TicketService.TicketCountForShift(4));
        Assert.Equal(3, TicketService.TicketCountForShift(5));
    }

    [Fact]
    public void AShift_DrawsTheSameTicketsEveryTime()
    {
        var service = Create();

        var first = service.GetTickets(1).Select(t => t.Id).ToList();
        var again = service.GetTickets(1).Select(t => t.Id).ToList();

        Assert.Equal(first, again);
        Assert.InRange(service.Total(1), 1, 5);   // each shift draws one to five tickets
        Assert.Equal(first.Count, service.Total(1));
        Assert.Equal(first.Count, service.GetTickets(1).Select(t => t.Subject).Distinct().Count());
    }

    [Fact]
    public void SeedContainsThirtyQuestionPromptsAcrossOneHundredTwentyEmployeeTickets()
    {
        var tickets = new InMemoryTicketSeed().Tickets;

        Assert.Equal(120, tickets.Count);
        Assert.Equal(30, tickets.Select(t => t.Subject).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void AQuestionPromptIsNotRepeatedAcrossShiftsInTheSameRun()
    {
        var service = Create();
        var subjects = Enumerable.Range(1, 5)
            .SelectMany(shift => service.GetTickets(shift))
            .Select(ticket => ticket.Subject)
            .ToList();

        Assert.Equal(subjects.Count, subjects.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void ACorrectFirstAnswer_ScoresTwoAndClosesTheTicket()
    {
        var service = Create();
        var id = service.GetTickets(1)[0].Id;

        var result = service.Answer(1, id, Right(id));

        Assert.NotNull(result);
        Assert.True(result!.IsCorrect);
        Assert.Equal(2, result.Points);
        Assert.Equal(1, service.Resolved(1));
        Assert.Null(service.Answer(1, id, Right(id)));
    }

    [Fact]
    public void ACorrectSecondAnswer_ScoresOne()
    {
        var service = Create();
        var id = service.GetTickets(1)[0].Id;

        var first = service.Answer(1, id, Wrong(id));
        var second = service.Answer(1, id, Right(id));

        Assert.False(first!.IsResolved);
        Assert.Equal(1, second!.Points);
    }

    [Fact]
    public void ThreeWrongAnswers_CloseTheTicketWithZeroPoints()
    {
        var service = Create();
        var id = service.GetTickets(1)[0].Id;

        service.Answer(1, id, Wrong(id));
        service.Answer(1, id, Wrong(id));
        var last = service.Answer(1, id, Wrong(id));

        Assert.True(last!.IsResolved);
        Assert.False(last.IsCorrect);
        Assert.Equal(0, service.Points(1));
        Assert.Equal(1, service.Resolved(1));
    }

    [Fact]
    public void Reset_DrawsAgainForANewRun()
    {
        var service = Create();
        var id = service.GetTickets(1)[0].Id;
        service.Answer(1, id, Right(id));

        service.Reset();

        Assert.Equal(0, service.Resolved(1));
    }
}
