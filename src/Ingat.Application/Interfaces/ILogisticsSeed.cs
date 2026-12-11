using Ingat.Domain.Entities;

namespace Ingat.Application.Interfaces;

/// <summary>
/// The read-only seed data for the Goodman Logistic inventory and orders. Never changes during play:
/// what the player sees is a pure function of this data and the current shift number.
/// </summary>
public interface ILogisticsSeed
{
    int LastShift { get; }
    IReadOnlyList<Warehouse> Warehouses { get; }
    IReadOnlyList<Partner> Partners { get; }
    IReadOnlyList<CatalogItem> Items { get; }
    IReadOnlyList<InventoryEntry> Entries { get; }
    IReadOnlyList<InventoryEntry> PoolEntries => Array.Empty<InventoryEntry>();
    IReadOnlyList<OrderRequest> Orders { get; }
    IReadOnlyList<InventoryCheck> Checks { get; }

    // Stock that was already on the shelf before Shift 1 and has no inbound entry (SKU -> quantity)
    IReadOnlyDictionary<string, int> OpeningStock { get; }
}
