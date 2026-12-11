using Ingat.Domain.Entities;
using Ingat.Domain.Enums;

namespace Ingat.Infrastructure.Data.Seed;

// 120 routine records for the inventory view and generated order scenarios; excluded from stock totals
internal static class GeneratedInventory
{
    public static IReadOnlyList<InventoryEntry> Build(IReadOnlyList<CatalogItem> items, IReadOnlyList<Partner> partners, int shifts)
    {
        var verified = partners.Where(p => p.IsVerified).ToList();
        var suppliers = verified.Where(p => p.IsInbound).ToList();
        var customers = verified.Where(p => !p.IsInbound).ToList();

        return Enumerable.Range(0, 120).Select(i =>
        {
            bool inbound = i % 2 == 0;
            var item = items[i / 2 % items.Count];
            var party = inbound ? suppliers[i / 2 % suppliers.Count] : customers[i / 2 % customers.Count];
            string wh = item.Handling.Contains("Cold chain") ? "WH-MUN" : "WH-VAL";
            int qty = 20 + i * 37 % 480;
            var status = inbound
                ? new[] { EntryStatus.Scheduled, EntryStatus.InTransit, EntryStatus.Arrived }[i / 2 % 3]
                : (i / 2 % 2 == 0 ? EntryStatus.Scheduled : EntryStatus.Delivered);
            var states = Enumerable.Range(1, shifts)
                .Select(s => new EntryShiftState(s, status, qty, null, null, "Routine record")).ToList();

            return new InventoryEntry($"INV-{101 + i}", inbound ? Direction.Inbound : Direction.Outbound, party.Name,
                inbound ? party.Place : wh, inbound ? wh : party.Place, item.Sku, qty,
                inbound ? $"LOT-{5000 + i}" : null, inbound ? null : "Earlier stock", wh, null, "Luzon Express Trucking",
                $"{(inbound ? "PO" : "SO")}-{6000 + i}", $"DR-{70000 + i}", item.Handling, states);
        }).ToList();
    }
}
