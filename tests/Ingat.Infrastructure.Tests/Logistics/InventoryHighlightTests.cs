using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Logistics;

public class InventoryHighlightTests
{
    private static readonly InMemoryLogisticsSeed Seed = new();

    private static LogisticsRunService NewRun() => new(Seed);

    private static IReadOnlyList<string> Linked(LogisticsRunService run) =>
        run.GetEntries()
            .Where(e => e.IsLinkedToPendingOrder)
            .Select(e => e.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

    private static void AcceptAllAndAdvance(LogisticsRunService run)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList())
            run.Decide(order.Id, true);

        run.EndShift();
        run.ContinueToNextShift();
    }

    [Fact]
    public void EveryShift_HighlightsExactlyTheEntriesThatMatchPendingOrders()
    {
        // Orders without an entry (SO-7728, SO-7734, PO-2054) highlight nothing
        var expected = new[]
        {
            new[] { "INV-001", "INV-008", "INV-009" },
            new[] { "INV-006", "INV-008", "INV-010" },
            new[] { "INV-011", "INV-012" },
            new[] { "INV-004", "INV-013" },
            new[] { "INV-014" },
        };

        var run = NewRun();
        for (int shift = 1; shift <= 5; shift++)
        {
            Assert.Equal(expected[shift - 1], Linked(run));
            AcceptAllAndAdvance(run);
        }
    }

    [Fact]
    public void DecidingAnOrder_RemovesTheHighlightOfItsEntry()
    {
        var run = NewRun();
        Assert.Contains("INV-008", Linked(run));

        var order = run.GetOrders().First(o => o.OrderNumber == "SO-7722" && o.CanDecide);
        run.Decide(order.Id, true);

        Assert.DoesNotContain("INV-008", Linked(run));
        Assert.Contains("INV-001", Linked(run));
    }

    [Fact]
    public void AfterTheShiftEnds_NothingIsHighlighted()
    {
        var run = NewRun();
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList())
            run.Decide(order.Id, true);
        run.EndShift();

        Assert.Empty(Linked(run));
    }

    [Fact]
    public void ADuplicateRequest_HighlightsTheEntryOfTheOrderAlreadyInProgress()
    {
        var run = NewRun();
        AcceptAllAndAdvance(run);

        // The second SO-7722 request arrives in Shift 2, and INV-008 is the entry it points to
        Assert.Contains("INV-008", Linked(run));
    }

    [Fact]
    public void AnEntry_KnowsItsOrderNumber_AndExplainsTheLink()
    {
        var run = NewRun();

        var entry = run.FindEntry("INV-008")!;

        Assert.Equal("SO-7722", entry.OrderNumber);
        Assert.True(entry.IsLinkedToPendingOrder);
        Assert.Equal("Order SO-7722 is waiting for your decision", entry.LinkText);

        var other = run.FindEntry("INV-002")!;
        Assert.Equal("PO-2038", other.OrderNumber);
        Assert.False(other.IsLinkedToPendingOrder);
        Assert.Equal("", other.LinkText);
    }
}