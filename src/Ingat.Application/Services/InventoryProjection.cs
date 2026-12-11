using System.Globalization;
using Ingat.Application.DTOs;
using Ingat.Application.Interfaces;
using Ingat.Application.Validation;
using Ingat.Domain.Entities;
using Ingat.Domain.Enums;
using Ingat.Domain.ValueObjects;

namespace Ingat.Application.Services;

/// <summary>
/// Builds the inventory the player sees. A pure function of the seed data and the shift number:
/// nothing random, nothing stored, and player decisions never change it (rules R1-R10).
/// </summary>
public sealed class InventoryProjection
{
    private static readonly HashSet<EntryStatus> ReservingStatuses = new() { EntryStatus.PendingPick, EntryStatus.Picked, EntryStatus.Packed };
    private static readonly HashSet<EntryStatus> LeftTheShelf = new() { EntryStatus.Dispatched, EntryStatus.Delivered, EntryStatus.Archived };

    // Statuses that are a side step, not the next step of the normal path (so they never count as "expected")
    private static readonly HashSet<EntryStatus> SideStatuses = new()
    {
        EntryStatus.OnHold, EntryStatus.Rejected, EntryStatus.Cancelled, EntryStatus.ExpiredWrittenOff, EntryStatus.Archived
    };

    private readonly ILogisticsSeed _seed;
    private readonly Dictionary<string, CatalogItem> _items;
    private readonly Dictionary<string, Partner> _partners;

    public InventoryProjection(ILogisticsSeed seed)
    {
        _seed = seed;
        _items = seed.Items.ToDictionary(i => i.Sku);
        _partners = seed.Partners.ToDictionary(p => p.Name);
    }

    /// <summary>The active list at a shift: entries that exist and are not archived. Updated entries first, then by id.</summary>
    public IReadOnlyList<InventoryEntryDto> ActiveEntries(int shift) =>
        BuildAll(shift, includeArchived: false)
            .OrderByDescending(e => e.UpdatedThisShift)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .ToList();

    /// <summary>Entries that left the active list (rule R5). They stay visible in Logs and Reports.</summary>
    public IReadOnlyList<InventoryEntryDto> ArchivedEntries(int shift) =>
        BuildAll(shift, includeArchived: true).Where(e => e.Status == EntryStatus.Archived)
            .OrderBy(e => e.Id, StringComparer.Ordinal).ToList();

    public InventoryEntryDto? Find(string entryId, int shift) =>
        BuildAll(shift, includeArchived: true).FirstOrDefault(e => e.Id == entryId);

    /// <summary>One line per change of every entry up to the shift (rule R7).</summary>
    public IReadOnlyList<ChangeLineDto> ChangeHistory(int shift) =>
        AllEntries.SelectMany(e => HistoryOf(e, shift)).OrderBy(l => l.Shift).ThenBy(l => l.EntryId, StringComparer.Ordinal).ToList();

    /// <summary>On hand, reserved and available per item (section 5). Calculated, never stored.</summary>
    public IReadOnlyList<StockLineDto> StockSummary(int shift)
    {
        var lines = new List<StockLineDto>();
        foreach (var item in _seed.Items)
        {
            int onHand = _seed.OpeningStock.TryGetValue(item.Sku, out var opening) ? opening : 0;
            int reserved = 0;

            foreach (var entry in _seed.Entries.Where(e => e.Sku == item.Sku))
            {
                var state = entry.StateAt(shift);
                if (state is null) continue;

                if (entry.Direction == Direction.Inbound)
                {
                    // Goods at the dock (Arrived, Inspected) are not on hand yet. The quantity is already net of dispatches.
                    if (state.Status == EntryStatus.Stored) onHand += state.Quantity;
                    continue;
                }

                // Outbound lots drawn from the opening stock are taken off the shelf once dispatched
                if (entry.SourceLot == "Opening stock" && LeftTheShelf.Contains(state.Status)) onHand -= state.Quantity;
                if (ReservingStatuses.Contains(state.Status)) reserved += state.Quantity;
            }

            onHand = Math.Max(0, onHand);
            int available = Math.Max(0, onHand - reserved);
            lines.Add(new StockLineDto(item.Sku, item.Name, item.Unit, onHand, reserved, available, item.ReorderLevel,
                available < item.ReorderLevel));
        }
        return lines;
    }

    public ContactDto GetContact(string partnerName, bool reveal)
    {
        if (!_partners.TryGetValue(partnerName, out var p)) return new ContactDto("—", "—", "—", true);
        return reveal
            ? new ContactDto(p.ContactPerson, p.ContactNumber, p.ContactEmail, false)
            : new ContactDto(Masking.Person(p.ContactPerson), Masking.Number(p.ContactNumber), Masking.Email(p.ContactEmail), true);
    }

    private IEnumerable<InventoryEntryDto> BuildAll(int shift, bool includeArchived)
    {
        var stock = StockSummary(shift).ToDictionary(s => s.Sku);

        foreach (var entry in AllEntries)
        {
            var state = entry.StateAt(shift);
            if (state is null) continue;
            if (!includeArchived && state.Status == EntryStatus.Archived) continue;
            yield return Build(entry, state, shift, stock[entry.Sku]);
        }
    }

    private IEnumerable<InventoryEntry> AllEntries => _seed.Entries.Concat(_seed.PoolEntries);

    private InventoryEntryDto Build(InventoryEntry entry, EntryShiftState state, int shift, StockLineDto stock)
    {
        var item = _items[entry.Sku];
        var partner = _partners[entry.Counterparty];
        bool inbound = entry.Direction == Direction.Inbound;

        var upTo = entry.States.Where(s => s.Shift <= shift).ToList();
        int statusSince = StatusSince(upTo);
        int lastUpdated = LastUpdated(upTo);
        bool updated = lastUpdated == shift;
        int? expected = ExpectedShift(entry, shift, state);
        string expectedText = expected is null ? "—" : expected.Value.ToString(CultureInfo.InvariantCulture);

        // The bin is only known once the goods have been stored
        string? bin = upTo.Any(s => s.Status is EntryStatus.Stored or EntryStatus.ExpiredWrittenOff) ? entry.Bin : null;

        string place = partner.Place;
        string partyLine = inbound ? $"From: {partner.Name}, {place}" : $"To: {partner.Name}, {place}";
        string itemText = $"{item.Name} ({item.Sku})";
        string quantityText = $"{state.Quantity:N0} {item.Unit}";

        var badges = new List<string>();
        if (updated) badges.Add("Updated this shift");
        if (state.ExpiresToday) badges.Add("Expires today");
        else if (state.NearExpiry) badges.Add("Near expiry");
        if (state.Status == EntryStatus.OnHold) badges.Add("On Hold");
        if (!partner.IsVerified) badges.Add("Unverified");
        // Only entries that hold physical stock carry the low stock warning
        if (stock.IsLow && state.Status is EntryStatus.Stored or EntryStatus.ExpiredWrittenOff) badges.Add("Low stock");

        string handling = entry.HandlingFlags.Count == 0 ? "—" : string.Join(", ", entry.HandlingFlags);
        long total = item.UnitValueCentavos * state.Quantity;
        string weight = (state.Quantity * item.UnitWeightKg).ToString("N2", CultureInfo.InvariantCulture) + " kg";

        var fields = new List<FieldDto>
        {
            new("Entry ID", entry.Id),
            new("Direction", StatusLabels.Of(entry.Direction)),
            new("Status", $"{StatusLabels.Of(state.Status)} (since shift {statusSince})"),
            new(inbound ? "From (supplier or shipper)" : "To (customer)", $"{partner.Name}, {place}"),
            new("Counterparty verified", partner.IsVerified ? "Verified" : "Unverified"),
            new("Origin", entry.Origin),
            new("Destination", entry.Destination),
            new("Item", itemText),
            new("Quantity", state.QuantityConfirmed is null
                ? $"{entry.OrderedQuantity:N0} {item.Unit} expected"
                : $"{state.Quantity:N0} {item.Unit} listed ({entry.OrderedQuantity:N0} expected, {state.QuantityConfirmed:N0} confirmed)"),
            new("Declared unit value", Money.Format(item.UnitValueCentavos)),
            new("Total value", Money.Format(total)),
            new("Total weight", weight),
            new(inbound ? "Lot number" : "Source lot", (inbound ? entry.Lot : entry.SourceLot) ?? "—"),
            new("Warehouse", entry.Warehouse),
            new("Bin location", bin ?? "—"),
            new("Carrier", entry.Carrier ?? "Customer pickup"),
            new(inbound ? "Purchase order" : "Sales order", entry.OrderNumber),
            new("Shipment reference", entry.ShipmentReference ?? "—"),
            new("Expected shift", expectedText),
            new("Handling flags", handling),
            new("Warehouse notes", state.Note ?? "—"),
            new("Last updated", $"Shift {lastUpdated}"),
        };

        return new InventoryEntryDto(
            entry.Id, entry.Direction, StatusLabels.Of(entry.Direction), state.Status, StatusLabels.Of(state.Status),
            partner.Name, partner.IsVerified, partyLine, itemText, quantityText, entry.Warehouse, expectedText,
            updated, badges, state.Note, fields, HistoryOf(entry, shift).ToList(), partner.Name,
            Array.Empty<FlagStateDto>());
    }

    // The shift in which the current status began
    private static int StatusSince(List<EntryShiftState> upTo)
    {
        int since = upTo[^1].Shift;
        for (int i = upTo.Count - 1; i >= 0 && upTo[i].Status == upTo[^1].Status; i--) since = upTo[i].Shift;
        return since;
    }

    private static int LastUpdated(List<EntryShiftState> upTo)
    {
        int last = upTo[0].Shift;
        for (int i = 1; i < upTo.Count; i++)
            if (Changed(upTo[i - 1], upTo[i])) last = upTo[i].Shift;
        return last;
    }

    private static bool Changed(EntryShiftState a, EntryShiftState b) =>
        a.Status != b.Status || a.Quantity != b.Quantity || a.QuantityConfirmed != b.QuantityConfirmed ||
        a.Note != b.Note || a.NearExpiry != b.NearExpiry || a.ExpiresToday != b.ExpiresToday;

    // The next shift in which the normal path moves on. Holds and write-offs are never announced in advance.
    private static int? ExpectedShift(InventoryEntry entry, int shift, EntryShiftState current)
    {
        foreach (var next in entry.States.Where(s => s.Shift > shift))
            if (next.Status != current.Status && !SideStatuses.Contains(next.Status)) return next.Shift;
        return null;
    }

    private static IEnumerable<ChangeLineDto> HistoryOf(InventoryEntry entry, int shift)
    {
        var upTo = entry.States.Where(s => s.Shift <= shift).ToList();
        for (int i = 0; i < upTo.Count; i++)
        {
            var s = upTo[i];
            if (i == 0)
            {
                yield return new ChangeLineDto(entry.Id, s.Shift, null, s.Status, null, s.Quantity, s.Reason);
                continue;
            }
            if (Changed(upTo[i - 1], s))
                yield return new ChangeLineDto(entry.Id, s.Shift, upTo[i - 1].Status, s.Status, upTo[i - 1].Quantity, s.Quantity, s.Reason);
        }
    }
}
