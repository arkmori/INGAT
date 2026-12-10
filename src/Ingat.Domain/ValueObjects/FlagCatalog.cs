using Ingat.Domain.Enums;

namespace Ingat.Domain.ValueObjects;

public sealed record FlagReasonInfo(
    FlagReason Reason, string Code, string Label, string Meaning, bool ForOrders, bool ForEntries, int UnlockShift);

/// <summary>The fixed list of flag reasons the player can pick from (context doc section 7.2).</summary>
public static class FlagCatalog
{
    // Reasons that no scenario uses yet. They stay hidden until a writer gives them a real unlock shift.
    public const int NotUsedYet = int.MaxValue;

    public static IReadOnlyList<FlagReasonInfo> All { get; } = new[]
    {
        new FlagReasonInfo(FlagReason.OrderNotFound, "D1", "Order not found in inventory", "No entry has this order number", true, false, 1),
        new FlagReasonInfo(FlagReason.ItemMismatch, "D2", "Item mismatch", "Item or SKU differs from the entry", true, false, NotUsedYet),
        new FlagReasonInfo(FlagReason.QuantityMismatch, "D3", "Quantity mismatch", "Quantity differs from the entry", true, false, 1),
        new FlagReasonInfo(FlagReason.CompanyNameMismatch, "D4", "Company name mismatch", "Company name differs from the entry, including lookalike names", true, false, 2),
        new FlagReasonInfo(FlagReason.UnverifiedCompany, "D5", "Unverified company", "Company is not on the partner list", true, true, 3),
        new FlagReasonInfo(FlagReason.RouteMismatch, "D6", "Route mismatch", "Ship from or ship to differs from the entry", true, false, NotUsedYet),
        new FlagReasonInfo(FlagReason.PriceMismatch, "D7", "Price mismatch", "Unit price differs from the catalog", true, false, NotUsedYet),
        new FlagReasonInfo(FlagReason.StatusConflict, "D8", "Status conflict", "Order claims something the entry's status contradicts", true, false, NotUsedYet),
        new FlagReasonInfo(FlagReason.DuplicateOrder, "D9", "Duplicate order", "The same order was already accepted", true, false, 2),
        new FlagReasonInfo(FlagReason.InsufficientStock, "D10", "Insufficient stock", "Quantity is more than the available stock", true, false, 3),
        new FlagReasonInfo(FlagReason.ShipmentReferenceMismatch, "D11", "Shipment reference mismatch", "Shipment number differs from the entry", true, false, 4),
        new FlagReasonInfo(FlagReason.UnusualPaymentTerms, "D12", "Unusual payment terms", "Terms such as pay after pickup or changed bank details", true, false, 3),
        new FlagReasonInfo(FlagReason.UnsafeAttachment, "D13", "Unsafe attachment", "Attachment name looks dangerous, for example a double extension", true, false, 5),
        new FlagReasonInfo(FlagReason.QuantityShortfallOrDamage, "I1", "Quantity shortfall or damage", "Received quantity is less than expected", false, true, 3),
        new FlagReasonInfo(FlagReason.ExpiringOrExpiredStock, "I2", "Expiring or expired stock", "Perishable stock near or past its shelf life", false, true, 4),
        new FlagReasonInfo(FlagReason.UnexplainedStockAdjustment, "I3", "Unexplained stock adjustment", "Quantity dropped with no matching movement", false, true, 4),
        new FlagReasonInfo(FlagReason.ShipmentDocumentsOnHold, "I4", "Shipment documents on hold", "Entry is on hold because its documents do not match", false, true, 4),
    };

    public static FlagReasonInfo Get(FlagReason reason) => All.First(f => f.Reason == reason);

    public static IReadOnlyList<FlagReasonInfo> For(RecordKind kind) =>
        All.Where(f => kind == RecordKind.Order ? f.ForOrders : f.ForEntries).ToList();

    public static bool Applies(RecordKind kind, FlagReason reason) => For(kind).Any(f => f.Reason == reason);

    // True once the player has met this reason in the game (Fix 2: reasons are introduced shift by shift)
    public static bool IsAvailable(FlagReason reason, int shift) => Get(reason).UnlockShift <= shift;
}