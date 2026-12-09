using Ingat.Domain.Enums;

namespace Ingat.Domain.Entities;

/// <summary>Hidden ground truth for one order. The player never sees it; it drives scoring and the correction message.</summary>
public sealed record OrderTruth(
    string? MatchingEntryId,
    IReadOnlyList<FlagReason> Discrepancies,
    bool ShouldAccept,
    string Explanation);

/// <summary>An order request that waits for the player's decision. Truth is null for orders accepted before Shift 1.</summary>
public sealed record OrderRequest(
    string Id,                 // unique request id, because the same order number can arrive twice
    string OrderNumber,
    OrderType Type,
    int ReceivedShift,         // 0 = accepted before Shift 1
    string Company,            // exactly as written on the request
    string Sku,
    string ItemName,
    int Quantity,
    string Unit,
    long UnitPriceCentavos,
    string ShipFrom,
    string ShipTo,
    int RequiredByShift,
    string Terms,
    string? ShipmentReference,
    string? Attachment,        // display text only, there is never a real file
    OrderTruth? Truth)
{
    public bool IsEarlier => ReceivedShift == 0;
}

/// <summary>A planned discrepancy in the inventory that the player should flag.</summary>
public sealed record InventoryCheck(
    string EntryId,
    int VisibleShift,
    FlagReason ExpectedFlag,
    string Condition);
