namespace Ingat.Domain.Enums;

public enum Direction { Inbound, Outbound }

/// <summary>Where a consignment line is in its life. Statuses only move forward (rule R1).</summary>
public enum EntryStatus
{
    // Inbound path
    Scheduled, InTransit, Arrived, Inspected, Stored,
    // Outbound path
    PendingPick, Picked, Packed, Dispatched, Delivered,
    // Side and end states
    OnHold, Rejected, Cancelled, ExpiredWrittenOff, Archived
}

public enum OrderType { Purchase, Sales }

public enum OrderStatus { PendingReview, Accepted, Denied }

public enum RecordKind { Order, InventoryEntry }

/// <summary>Best = 2, Acceptable = 1, Unsafe = 0.</summary>
public enum Rating { Unsafe = 0, Acceptable = 1, Best = 2 }

/// <summary>The fixed flag reasons (D1-D13 for orders, I1-I4 for inventory entries).</summary>
public enum FlagReason
{
    OrderNotFound,              // D1
    ItemMismatch,               // D2
    QuantityMismatch,           // D3
    CompanyNameMismatch,        // D4
    UnverifiedCompany,          // D5 (orders and inventory entries)
    RouteMismatch,              // D6
    PriceMismatch,              // D7
    StatusConflict,             // D8
    DuplicateOrder,             // D9
    InsufficientStock,          // D10
    ShipmentReferenceMismatch,  // D11
    UnusualPaymentTerms,        // D12
    UnsafeAttachment,           // D13
    QuantityShortfallOrDamage,  // I1
    ExpiringOrExpiredStock,     // I2
    UnexplainedStockAdjustment, // I3
    ShipmentDocumentsOnHold     // I4
}
