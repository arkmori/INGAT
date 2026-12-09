using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Application.Validation;
using Ingat.Domain.Enums;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Logistics;

public class LogisticsRunServiceTests
{
    private static readonly InMemoryLogisticsSeed Seed = new();

    private static LogisticsRunService NewRun() => new(Seed);

    // Plays the current shift the best way: right decision, exactly the expected flags, flags on the planned inventory problems
    private static ShiftResultDto PlayShift(LogisticsRunService run, bool perfect = true, bool acceptEverything = false)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList())
        {
            var truth = Seed.Orders.First(o => o.Id == order.Id).Truth!;
            run.Decide(order.Id, acceptEverything || truth.ShouldAccept);
            if (perfect)
                foreach (var reason in truth.Discrepancies) run.ToggleFlag(RecordKind.Order, order.Id, reason);
        }

        if (perfect)
            foreach (var check in Seed.Checks.Where(c => c.VisibleShift == run.CurrentShift))
                run.ToggleFlag(RecordKind.InventoryEntry, check.EntryId, check.ExpectedFlag);

        var result = run.EndShift()!;
        run.ContinueToNextShift();
        return result;
    }

    [Fact]
    public void ActiveEntryCounts_MatchTheDocument()
    {
        var run = NewRun();
        var counts = new List<int>();
        for (int shift = 1; shift <= 5; shift++)
        {
            counts.Add(run.GetEntries().Count);
            PlayShift(run);
        }
        Assert.Equal(new[] { 9, 10, 12, 12, 13 }, counts);
    }

    [Fact]
    public void StockSummary_MatchesTheDocumentTable_EveryShift()
    {
        // sku -> (on hand, reserved) for shifts 1 to 5 (document section 10.4)
        var expected = new Dictionary<string, (int, int)[]>
        {
            ["GLI-ELEC-1001"] = new[] { (0, 0), (0, 0), (236, 120), (236, 120), (116, 0) },
            ["GLI-ELEC-1020"] = new[] { (0, 0), (0, 0), (0, 0), (0, 0), (0, 0) },
            ["GLI-ELEC-1050"] = new[] { (0, 0), (0, 0), (0, 0), (480, 0), (480, 0) },
            ["GLI-PACK-2003"] = new[] { (5000, 0), (5000, 0), (5000, 0), (4940, 0), (4940, 0) },
            ["GLI-PACK-2010"] = new[] { (0, 0), (0, 0), (0, 0), (0, 0), (0, 0) },
            ["GLI-FOOD-3002"] = new[] { (800, 500), (800, 500), (300, 0), (300, 0), (0, 0) },
            ["GLI-PART-4010"] = new[] { (0, 0), (0, 0), (0, 0), (0, 0), (1200, 400) },
            ["GLI-MED-5001"] = new[] { (600, 250), (600, 250), (350, 0), (350, 0), (350, 0) },
            ["GLI-GOOD-6001"] = new[] { (600, 0), (600, 0), (600, 0), (600, 0), (600, 0) },
        };

        var run = NewRun();
        for (int shift = 1; shift <= 5; shift++)
        {
            foreach (var line in run.GetStockSummary())
            {
                var (onHand, reserved) = expected[line.Sku][shift - 1];
                Assert.Equal(onHand, line.OnHand);
                Assert.Equal(reserved, line.Reserved);
            }
            PlayShift(run);
        }
    }

    [Fact]
    public void PerfectPlay_ScoresAllThirtyEightPoints()
    {
        var run = NewRun();
        for (int i = 0; i < 5; i++) PlayShift(run);

        Assert.Equal(RunPhase.Complete, run.Phase);
        Assert.Equal(38, run.Summary.Points);
        Assert.Equal(38, run.Summary.MaxPoints);
    }

    [Fact]
    public void ScoredItemsPerShift_MatchTheDocument()
    {
        var run = NewRun();
        var counts = new List<int>();
        for (int i = 0; i < 5; i++) counts.Add(PlayShift(run).Items.Count);
        Assert.Equal(new[] { 4, 3, 5, 5, 2 }, counts);
    }

    [Fact]
    public void AcceptingEverything_IsUnsafeForEveryBadOrder_AndShowsACorrection()
    {
        var run = NewRun();
        var all = new List<ScoredItemDto>();
        for (int i = 0; i < 5; i++) all.AddRange(PlayShift(run, perfect: false, acceptEverything: true).Items);

        var unsafeItems = all.Where(i => i.Kind == "Order" && i.IsUnsafe).ToList();
        Assert.Equal(8, unsafeItems.Count);
        Assert.All(unsafeItems, i => Assert.True(i.HasCorrection));
    }

    [Fact]
    public void DenyingALegitimateOrder_IsAcceptable_WithACorrection()
    {
        var run = NewRun();
        foreach (var o in run.GetOrders().Where(o => o.CanDecide)) run.Decide(o.Id, false);

        var po2041 = run.EndShift()!.Items.First(i => i.Label == "PO-2041");
        Assert.Equal(Rating.Acceptable, po2041.Rating);
        Assert.True(po2041.HasCorrection);
    }

    [Fact]
    public void CorrectDecisionWithAMissingFlag_IsAcceptable()
    {
        var run = NewRun();
        foreach (var o in run.GetOrders().Where(o => o.CanDecide))
            run.Decide(o.Id, Seed.Orders.First(s => s.Id == o.Id).Truth!.ShouldAccept);

        var item = run.EndShift()!.Items.First(i => i.Label == "SO-7725");
        Assert.Equal(Rating.Acceptable, item.Rating);
    }

    [Fact]
    public void EndShift_IsBlocked_UntilEveryPendingOrderHasADecision()
    {
        var run = NewRun();
        Assert.False(run.CanEndShift);
        Assert.Null(run.EndShift());

        var pending = run.GetOrders().Where(o => o.CanDecide).ToList();
        for (int i = 0; i < pending.Count - 1; i++) run.Decide(pending[i].Id, true);
        Assert.False(run.CanEndShift);

        run.Decide(pending[^1].Id, true);
        Assert.True(run.CanEndShift);
    }

    [Fact]
    public void Decisions_AreFinal()
    {
        var run = NewRun();
        var id = run.GetOrders().First(o => o.CanDecide).Id;

        Assert.True(run.Decide(id, true));
        Assert.False(run.Decide(id, false));
        Assert.Equal(OrderStatus.Accepted, run.GetOrders().First(o => o.Id == id).Status);
    }

    [Fact]
    public void Decisions_NeverChangeTheInventory()
    {
        var before = NewRun().GetEntries().Select(e => (e.Id, e.StatusText, e.QuantityText)).ToList();

        var run = NewRun();
        foreach (var o in run.GetOrders().Where(o => o.CanDecide)) run.Decide(o.Id, true);
        var after = run.GetEntries().Select(e => (e.Id, e.StatusText, e.QuantityText)).ToList();

        Assert.Equal(before, after);
    }

    [Fact]
    public void Flags_CanBeRemovedInTheSameShift_ButAreLockedAfterwards()
    {
        var run = NewRun();
        var id = run.GetOrders().First(o => o.OrderNumber == "SO-7725").Id;

        Assert.True(run.ToggleFlag(RecordKind.Order, id, FlagReason.QuantityMismatch));
        Assert.Single(run.GetFlags(RecordKind.Order, id));
        Assert.True(run.ToggleFlag(RecordKind.Order, id, FlagReason.QuantityMismatch));
        Assert.Empty(run.GetFlags(RecordKind.Order, id));

        run.ToggleFlag(RecordKind.InventoryEntry, "INV-005", FlagReason.UnverifiedCompany);
        foreach (var o in run.GetOrders().Where(o => o.CanDecide)) run.Decide(o.Id, true);
        run.EndShift();
        run.ContinueToNextShift();

        var flag = Assert.Single(run.GetFlags(RecordKind.InventoryEntry, "INV-005"));
        Assert.True(flag.IsLocked);
        Assert.False(run.ToggleFlag(RecordKind.InventoryEntry, "INV-005", FlagReason.UnverifiedCompany));
    }

    [Fact]
    public void FlagReasons_MustFitTheKindOfRecord()
    {
        var run = NewRun();
        Assert.False(run.ToggleFlag(RecordKind.InventoryEntry, "INV-001", FlagReason.DuplicateOrder));
        Assert.False(run.ToggleFlag(RecordKind.Order, "ORD-S1-01", FlagReason.QuantityShortfallOrDamage));
    }

    [Fact]
    public void EarlierOrders_AreAcceptedAndCannotBeChanged()
    {
        var run = NewRun();
        var earlier = run.GetOrders().Where(o => o.IsEarlier).ToList();

        Assert.Equal(4, earlier.Count);
        Assert.All(earlier, o => Assert.Equal(OrderStatus.Accepted, o.Status));
        Assert.All(earlier, o => Assert.False(run.Decide(o.Id, false)));
    }

    [Fact]
    public void NewOrdersAppear_OnlyInTheirShift()
    {
        var run = NewRun();
        Assert.DoesNotContain(run.GetOrders(), o => o.OrderNumber == "PO-2049");
        PlayShift(run);
        Assert.Contains(run.GetOrders(), o => o.OrderNumber == "PO-2049");
    }

    [Fact]
    public void ExpiredStrawberries_AreWrittenOff_AndLowStockShowsInShiftFive()
    {
        var run = NewRun();
        for (int i = 0; i < 4; i++) PlayShift(run);

        var inv003 = run.GetEntries().First(e => e.Id == "INV-003");
        Assert.Equal(EntryStatus.ExpiredWrittenOff, inv003.Status);
        Assert.Contains("Low stock", inv003.Badges);
        Assert.DoesNotContain(run.GetEntries(), e => e.Id == "INV-007"); // archived in shift 4
    }

    [Fact]
    public void Filters_NarrowTheEntryList()
    {
        var run = NewRun();
        var inbound = run.GetEntries(new InventoryFilter(Direction: "Inbound"));
        Assert.All(inbound, e => Assert.Equal(Direction.Inbound, e.Direction));

        var wh = run.GetEntries(new InventoryFilter(Warehouse: "WH-MUN"));
        Assert.Equal(new[] { "INV-003", "INV-008" }, wh.Select(e => e.Id).OrderBy(x => x).ToArray());
    }

    [Fact]
    public void Contacts_AreMaskedUnlessRevealed()
    {
        var run = NewRun();
        var masked = run.GetContact("Lumina Electronics Ltd.", reveal: false);
        var shown = run.GetContact("Lumina Electronics Ltd.", reveal: true);

        Assert.True(masked.IsMasked);
        Assert.DoesNotContain("Wei-Ling", masked.Person);
        Assert.EndsWith("0141", masked.Number);
        Assert.StartsWith("+63 9", masked.Number);
        Assert.Contains("•", masked.Number);
        Assert.False(shown.IsMasked);
        Assert.Equal("Wei-Ling Chen", shown.Person);
    }

    [Fact]
    public void Money_IsShownInPesos()
    {
        Assert.Equal("₱28,500.00", Money.Format(2850000));
    }

    [Fact]
    public void Reset_GoesBackToTheOpeningState()
    {
        var run = NewRun();
        PlayShift(run);
        run.Reset();

        Assert.Equal(1, run.CurrentShift);
        Assert.Equal(RunPhase.Working, run.Phase);
        Assert.Equal(9, run.GetEntries().Count);
        Assert.Equal(4, run.PendingCount);
    }
}
