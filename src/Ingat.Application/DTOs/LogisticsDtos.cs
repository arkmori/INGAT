using Ingat.Domain.Enums;

namespace Ingat.Application.DTOs;

public sealed record FieldDto(string Label, string Value);

public sealed record ChangeLineDto(
    string EntryId, int Shift, EntryStatus? OldStatus, EntryStatus NewStatus,
    int? OldQuantity, int NewQuantity, string Reason)
{
    public string Summary
    {
        get
        {
            var status = OldStatus is null
                ? $"New entry: {Domain.ValueObjects.StatusLabels.Of(NewStatus)}"
                : OldStatus == NewStatus
                    ? Domain.ValueObjects.StatusLabels.Of(NewStatus)
                    : $"{Domain.ValueObjects.StatusLabels.Of(OldStatus.Value)} → {Domain.ValueObjects.StatusLabels.Of(NewStatus)}";
            var qty = OldQuantity is not null && OldQuantity != NewQuantity ? $", quantity {OldQuantity:N0} → {NewQuantity:N0}" : "";
            return $"Shift {Shift}: {status}{qty}. {Reason}";
        }
    }
}

public sealed record FlagStateDto(FlagReason Reason, bool IsLocked);

/// <summary>What the Inventory tab shows for one entry at the current shift.</summary>
public sealed record InventoryEntryDto(
    string Id,
    Direction Direction,
    string DirectionText,
    EntryStatus Status,
    string StatusText,
    string Counterparty,
    bool CounterpartyVerified,
    string PartyLine,          // "From: company, place" or "To: company, place"
    string ItemText,           // "15.6-inch Business Laptop (GLI-ELEC-1001)"
    string QuantityText,       // "236 units"
    string Warehouse,
    string ExpectedShiftText,
    bool UpdatedThisShift,
    IReadOnlyList<string> Badges,
    string? Note,
    IReadOnlyList<FieldDto> Fields,
    IReadOnlyList<ChangeLineDto> History,
    string PartnerName,
    IReadOnlyList<FlagStateDto> Flags)
{
    public bool IsFlagged => Flags.Count > 0;
    public string BadgesText => string.Join("  |  ", Badges);

    // The order number on this entry (PO-xxxx or SO-xxxx)
    public string OrderNumber { get; init; } = "";

    // True when an order with this number is waiting for the player's decision
    public bool IsLinkedToPendingOrder { get; init; }

    public string LinkText => IsLinkedToPendingOrder ? $"Order {OrderNumber} is waiting for your decision" : "";
}

public sealed record StockLineDto(
    string Sku, string ItemName, string Unit, int OnHand, int Reserved, int Available, int ReorderLevel, bool IsLow)
{
    public string Status => IsLow ? "Low stock" : "OK";
}

public sealed record InventoryFilter(
    string? Direction = null, string? Status = null, string? Warehouse = null, string? Counterparty = null,
    bool FlaggedOnly = false)
{
    public static InventoryFilter None { get; } = new();
}

public sealed record InventoryFilterOptions(
    IReadOnlyList<string> Directions,
    IReadOnlyList<string> Statuses,
    IReadOnlyList<string> Warehouses,
    IReadOnlyList<string> Counterparties);

/// <summary>Partner contact details. Masked unless the player deliberately asks to reveal them.</summary>
public sealed record ContactDto(string Person, string Number, string Email, bool IsMasked);

public sealed record OrderDto(
    string Id,
    string OrderNumber,
    OrderType Type,
    string TypeText,
    int ReceivedShift,
    string Company,
    string Sku,
    string ItemName,
    string QuantityText,
    string UnitPriceText,
    string Route,
    int RequiredByShift,
    string Terms,
    string? ShipmentReference,
    string? Attachment,
    OrderStatus Status,
    string StatusText,
    int? DecidedInShift,
    bool IsEarlier,
    bool CanDecide,
    bool CanFlag,
    IReadOnlyList<FlagStateDto> Flags)
{
    public bool IsPending => Status == OrderStatus.PendingReview;
    public bool WasHandledCorrectly { get; init; }
}

/// <summary>One row of the side-by-side check: the same thing on the order and on the inventory record.</summary>
public sealed record ComparisonRowDto(string Label, string OrderValue, string EntryValue);

/// <summary>An order next to the inventory entry that has its order number (if there is one).</summary>
public sealed record OrderComparisonDto(
    OrderDto Order,
    bool EntryFound,
    string? EntryId,
    string Summary,
    IReadOnlyList<ComparisonRowDto> Rows);

public sealed record ScoredItemDto(
    string Label, string Kind, string YourAction, Rating Rating, string? Correction)
{
    public int Points => (int)Rating;
    public bool IsBest => Rating == Rating.Best;
    public bool IsAcceptable => Rating == Rating.Acceptable;
    public bool IsUnsafe => Rating == Rating.Unsafe;
    public bool HasCorrection => !string.IsNullOrEmpty(Correction);
    public string RatingText => Rating switch { Rating.Best => "Best (2)", Rating.Acceptable => "Acceptable (1)", _ => "Unsafe (0)" };
}

public sealed record ShiftResultDto(int Shift, IReadOnlyList<ScoredItemDto> Items, bool IsFinalShift)
{
    public int Points => Items.Sum(i => i.Points);
    public int MaxPoints => Items.Count * 2;
}

public sealed record RunSummaryDto(int Points, int MaxPoints, IReadOnlyList<ShiftResultDto> Shifts);

public enum RunPhase { Working, ReviewingResults, Complete }
