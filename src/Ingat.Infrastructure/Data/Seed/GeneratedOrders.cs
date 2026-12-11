using Ingat.Domain.Entities;
using Ingat.Domain.Enums;

namespace Ingat.Infrastructure.Data.Seed;

internal static class GeneratedOrders
{
    public static IReadOnlyList<OrderRequest> Build(IReadOnlyList<InventoryEntry> entries,
        IReadOnlyList<CatalogItem> items, int shifts)
    {
        var itemsBySku = items.ToDictionary(item => item.Sku);

        return entries.Select((entry, index) =>
        {
            var item = itemsBySku[entry.Sku];
            int receivedShift = index % shifts + 1;
            int quantity = entry.OrderedQuantity;
            string company = entry.Counterparty;
            string? shipmentReference = entry.ShipmentReference;
            FlagReason? discrepancy = null;
            string explanation = "The request matches its inventory entry.";

            if (index % 7 == 0)
            {
                if (receivedShift == 1 || (receivedShift < 4 && index % 2 != 0))
                {
                    quantity++;
                    discrepancy = FlagReason.QuantityMismatch;
                    explanation = "The request quantity differs from the inventory entry.";
                }
                else if (receivedShift < 4 || index % 3 == 1)
                {
                    company += " Group";
                    discrepancy = FlagReason.CompanyNameMismatch;
                    explanation = "The company name differs from the inventory entry.";
                }
                else
                {
                    shipmentReference = $"REF-{80000 + index}";
                    discrepancy = FlagReason.ShipmentReferenceMismatch;
                    explanation = "The shipment reference differs from the inventory entry.";
                }
            }

            var truth = new OrderTruth(entry.Id,
                discrepancy is null ? Array.Empty<FlagReason>() : new[] { discrepancy.Value },
                discrepancy is null, explanation);

            return new OrderRequest(
                $"ORD-G-{index + 1:000}", entry.OrderNumber,
                entry.Direction == Direction.Inbound ? OrderType.Purchase : OrderType.Sales,
                receivedShift, company, entry.Sku, item.Name, quantity, item.Unit, item.UnitValueCentavos,
                entry.Origin, entry.Destination, Math.Min(shifts, receivedShift + 1), "Net 30",
                shipmentReference, null, truth);
        }).ToList();
    }
}
