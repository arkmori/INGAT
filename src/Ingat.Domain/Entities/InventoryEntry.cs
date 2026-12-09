using Ingat.Domain.Enums;

namespace Ingat.Domain.Entities;

/// <summary>What one inventory entry looks like during one shift. Part of the seed data, read-only during play.</summary>
public sealed record EntryShiftState(
    int Shift,
    EntryStatus Status,
    int Quantity,            // shown in the list; for stored lots this is the remaining quantity
    int? QuantityConfirmed,  // received or dispatched amount, empty until known
    string? Note,            // short text written by the warehouse
    string Reason,           // why this state differs from the previous shift (feeds the change history)
    bool NearExpiry = false,
    bool ExpiresToday = false);

/// <summary>One consignment line moving in to or out of the warehouse. The same for every player.</summary>
public sealed class InventoryEntry
{
    public InventoryEntry(
        string id, Direction direction, string counterparty, string origin, string destination,
        string sku, int orderedQuantity, string? lot, string? sourceLot, string warehouse, string? bin,
        string? carrier, string orderNumber, string? shipmentReference, IReadOnlyList<string> handlingFlags,
        IReadOnlyList<EntryShiftState> states)
    {
        Id = id;
        Direction = direction;
        Counterparty = counterparty;
        Origin = origin;
        Destination = destination;
        Sku = sku;
        OrderedQuantity = orderedQuantity;
        Lot = lot;
        SourceLot = sourceLot;
        Warehouse = warehouse;
        Bin = bin;
        Carrier = carrier;
        OrderNumber = orderNumber;
        ShipmentReference = shipmentReference;
        HandlingFlags = handlingFlags;
        States = states.OrderBy(s => s.Shift).ToList();
    }

    public string Id { get; }
    public Direction Direction { get; }
    public string Counterparty { get; }
    public string Origin { get; }
    public string Destination { get; }
    public string Sku { get; }
    public int OrderedQuantity { get; }
    public string? Lot { get; }
    public string? SourceLot { get; }   // outbound only: "Opening stock" or the inbound entry id
    public string Warehouse { get; }
    public string? Bin { get; }
    public string? Carrier { get; }
    public string OrderNumber { get; }   // PO-xxxx for inbound, SO-xxxx for outbound
    public string? ShipmentReference { get; }
    public IReadOnlyList<string> HandlingFlags { get; }

    /// <summary>One state per shift in which the entry exists (it does not exist before its introduced shift).</summary>
    public IReadOnlyList<EntryShiftState> States { get; }

    public int IntroducedShift => States[0].Shift;

    public EntryShiftState? StateAt(int shift) => States.FirstOrDefault(s => s.Shift == shift);
}
