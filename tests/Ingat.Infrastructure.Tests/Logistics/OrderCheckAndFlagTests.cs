using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Domain.Enums;
using Ingat.Domain.ValueObjects;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Logistics;

public class OrderCheckAndFlagTests
{
    private static readonly InMemoryLogisticsSeed Seed = new();

    private static LogisticsRunService NewRun() => new(Seed);

    // Accepts everything and moves to the next shift
    private static void AdvanceShift(LogisticsRunService run)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList()) run.Decide(order.Id, true);
        run.EndShift();
        run.ContinueToNextShift();
    }

    // Makes the right accept or deny decision for every pending order
    private static void DecideCorrectly(LogisticsRunService run)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList())
            run.Decide(order.Id, Seed.Orders.First(s => s.Id == order.Id).Truth!.ShouldAccept);
    }

    private static OrderComparisonDto Compare(LogisticsRunService run, string orderNumber) =>
        run.CompareOrder(run.GetOrders().First(o => o.OrderNumber == orderNumber && o.CanFlag).Id)!;

    // ---------- Fix 1: side-by-side check ----------

    [Fact]
    public void Compare_ShowsTheMatchingEntryNextToTheOrder()
    {
        var run = NewRun();

        var comparison = Compare(run, "SO-7722");

        Assert.True(comparison.EntryFound);
        Assert.Equal("INV-008", comparison.EntryId);
        var number = comparison.Rows.First(r => r.Label == "Order number");
        Assert.Equal("SO-7722", number.OrderValue);
        Assert.Equal("SO-7722", number.EntryValue);
        var quantity = comparison.Rows.First(r => r.Label == "Quantity");
        Assert.Equal("500 trays", quantity.OrderValue);
        Assert.Equal("500 trays", quantity.EntryValue);
    }

    [Fact]
    public void Compare_ShowsDifferencesWithoutMarkingThem()
    {
        var run = NewRun();

        var quantity = Compare(run, "SO-7725").Rows.First(r => r.Label == "Quantity");

        Assert.Equal("350 boxes", quantity.OrderValue);
        Assert.Equal("250 boxes", quantity.EntryValue);
    }

    [Fact]
    public void Compare_ForAnOrderWithoutAnEntry_SaysSo()
    {
        var run = NewRun();

        var comparison = Compare(run, "SO-7728");

        Assert.False(comparison.EntryFound);
        Assert.Null(comparison.EntryId);
        Assert.Contains("SO-7728", comparison.Summary);
        Assert.Equal("—", comparison.Rows.First(r => r.Label == "Company").EntryValue);
    }

    [Fact]
    public void Compare_StockRow_CountsGoodsAlreadyReservedByTheOrdersOwnEntry()
    {
        var run = NewRun();

        // Strawberries: 800 on hand, 500 reserved by INV-008 itself, so all 800 are free for SO-7722
        var stock = Compare(run, "SO-7722").Rows.First(r => r.Label == "Stock");

        Assert.Equal("500 trays requested", stock.OrderValue);
        Assert.Equal("800 trays free (800 on hand)", stock.EntryValue);
    }

    [Fact]
    public void Compare_StockRow_ShowsTooLittleStockForAnOrderWithoutAnEntry()
    {
        var run = NewRun();
        AdvanceShift(run);
        AdvanceShift(run);

        var stock = Compare(run, "SO-7734").Rows.First(r => r.Label == "Stock");

        Assert.Equal("400 trays requested", stock.OrderValue);
        Assert.Equal("300 trays free (300 on hand)", stock.EntryValue);
    }

    [Fact]
    public void Compare_ShowsALookalikeCompanyNameAsWritten()
    {
        var run = NewRun();
        AdvanceShift(run);

        var company = Compare(run, "PO-2040").Rows.First(r => r.Label == "Company");

        Assert.Equal("Harbor1ink Freight Co.", company.OrderValue);
        Assert.Equal("Harborlink Freight Co.", company.EntryValue);
    }

    [Fact]
    public void Compare_ShowsThatAnUnverifiedBuyerIsNotOnThePartnerList()
    {
        var run = NewRun();
        AdvanceShift(run);
        AdvanceShift(run);

        var partner = Compare(run, "SO-7733").Rows.First(r => r.Label == "Partner list");

        Assert.Equal("Unverified", partner.EntryValue);
    }

    [Fact]
    public void Compare_PurchaseOrders_HaveNoStockRow()
    {
        var run = NewRun();

        var comparison = Compare(run, "PO-2041");

        Assert.DoesNotContain(comparison.Rows, r => r.Label == "Stock");
    }

    [Fact]
    public void Compare_ReturnsNull_ForAnOrderThatHasNotArrivedYet()
    {
        var run = NewRun();
        var later = Seed.Orders.First(o => o.OrderNumber == "PO-2049");

        Assert.Null(run.CompareOrder(later.Id));
    }

    // ---------- Fix 2: reasons unlock shift by shift ----------

    [Fact]
    public void FlagReasons_UnlockInTheShiftTheyAreTaught()
    {
        Assert.True(FlagCatalog.IsAvailable(FlagReason.OrderNotFound, 1));
        Assert.True(FlagCatalog.IsAvailable(FlagReason.QuantityMismatch, 1));
        Assert.False(FlagCatalog.IsAvailable(FlagReason.CompanyNameMismatch, 1));
        Assert.True(FlagCatalog.IsAvailable(FlagReason.CompanyNameMismatch, 2));
        Assert.False(FlagCatalog.IsAvailable(FlagReason.ShipmentReferenceMismatch, 3));
        Assert.True(FlagCatalog.IsAvailable(FlagReason.ShipmentReferenceMismatch, 4));
        Assert.False(FlagCatalog.IsAvailable(FlagReason.UnsafeAttachment, 4));
        Assert.True(FlagCatalog.IsAvailable(FlagReason.UnsafeAttachment, 5));
    }

    [Fact]
    public void ReasonsNoScenarioUsesYet_NeverUnlock()
    {
        Assert.False(FlagCatalog.IsAvailable(FlagReason.ItemMismatch, 5));
        Assert.False(FlagCatalog.IsAvailable(FlagReason.RouteMismatch, 5));
        Assert.False(FlagCatalog.IsAvailable(FlagReason.PriceMismatch, 5));
        Assert.False(FlagCatalog.IsAvailable(FlagReason.StatusConflict, 5));
    }

    [Fact]
    public void ALockedReason_CannotBeFlagged()
    {
        var run = NewRun();
        var id = run.GetOrders().First(o => o.OrderNumber == "SO-7725").Id;

        Assert.False(run.ToggleFlag(RecordKind.Order, id, FlagReason.DuplicateOrder));
        Assert.True(run.ToggleFlag(RecordKind.Order, id, FlagReason.QuantityMismatch));
    }

    [Fact]
    public void NewFlagReasons_ListWhatUnlocksInTheCurrentShift()
    {
        var run = NewRun();
        Assert.Equal(new[] { "Order not found in inventory", "Quantity mismatch" },
            run.NewFlagReasons.Select(f => f.Label).ToArray());

        AdvanceShift(run);
        Assert.Equal(new[] { "Company name mismatch", "Duplicate order" },
            run.NewFlagReasons.Select(f => f.Label).ToArray());
    }

    [Fact]
    public void EveryReasonThePlannedAnswersNeed_IsUnlockedWhenItIsNeeded()
    {
        foreach (var order in Seed.Orders.Where(o => o.Truth is not null))
            foreach (var reason in order.Truth!.Discrepancies)
                Assert.True(FlagCatalog.IsAvailable(reason, order.ReceivedShift),
                    $"{order.OrderNumber}: {reason} is not unlocked in shift {order.ReceivedShift}");

        foreach (var check in Seed.Checks)
            Assert.True(FlagCatalog.IsAvailable(check.ExpectedFlag, check.VisibleShift),
                $"{check.EntryId}: {check.ExpectedFlag} is not unlocked in shift {check.VisibleShift}");
    }

    // ---------- Fix 3: forgiving flag scoring ----------

    [Fact]
    public void OneExtraFlag_StillScoresBest_WhenTheOrderHasRealDiscrepancies()
    {
        var run = NewRun();
        var id = run.GetOrders().First(o => o.OrderNumber == "SO-7725").Id;
        DecideCorrectly(run);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.QuantityMismatch);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.OrderNotFound);

        var item = run.EndShift()!.Items.First(i => i.Label == "SO-7725");

        Assert.Equal(Rating.Best, item.Rating);
        Assert.Null(item.Correction);
        Assert.Contains("one extra flag is allowed", item.YourAction);
    }

    [Fact]
    public void TwoExtraFlags_DropTheRatingToAcceptable()
    {
        var run = NewRun();
        AdvanceShift(run);
        AdvanceShift(run);
        var id = run.GetOrders().First(o => o.OrderNumber == "SO-7734").Id;
        DecideCorrectly(run);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.OrderNotFound);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.InsufficientStock);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.UnverifiedCompany);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.UnusualPaymentTerms);

        var item = run.EndShift()!.Items.First(i => i.Label == "SO-7734");

        Assert.Equal(Rating.Acceptable, item.Rating);
        Assert.True(item.HasCorrection);
    }

    [Fact]
    public void OneExtraFlag_IsForgiven_ButAMissingFlag_IsNot()
    {
        var run = NewRun();
        AdvanceShift(run);
        AdvanceShift(run);
        var id = run.GetOrders().First(o => o.OrderNumber == "SO-7734").Id;
        DecideCorrectly(run);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.OrderNotFound);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.UnverifiedCompany);

        var item = run.EndShift()!.Items.First(i => i.Label == "SO-7734");

        Assert.Equal(Rating.Acceptable, item.Rating);
        Assert.Contains("a flag was missing", item.Correction);
    }

    [Fact]
    public void FlaggingACleanOrder_IsAcceptable_EvenWithOnlyOneFlag()
    {
        var run = NewRun();
        var id = run.GetOrders().First(o => o.OrderNumber == "PO-2041").Id;
        DecideCorrectly(run);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.OrderNotFound);

        var item = run.EndShift()!.Items.First(i => i.Label == "PO-2041");

        Assert.Equal(Rating.Acceptable, item.Rating);
        Assert.Contains("not there", item.Correction);
    }

    [Fact]
    public void AcceptingABadOrder_IsStillUnsafe_EvenWithEveryFlagRight()
    {
        var run = NewRun();
        var id = run.GetOrders().First(o => o.OrderNumber == "SO-7725").Id;
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList()) run.Decide(order.Id, true);
        run.ToggleFlag(RecordKind.Order, id, FlagReason.QuantityMismatch);

        var item = run.EndShift()!.Items.First(i => i.Label == "SO-7725");

        Assert.Equal(Rating.Unsafe, item.Rating);
    }
}