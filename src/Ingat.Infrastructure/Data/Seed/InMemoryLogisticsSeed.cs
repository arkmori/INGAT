using Ingat.Application.Interfaces;
using Ingat.Domain.Entities;
using Ingat.Domain.Enums;
using static Ingat.Domain.Enums.EntryStatus;
using static Ingat.Domain.Enums.FlagReason;

namespace Ingat.Infrastructure.Data.Seed;

/// <summary>
/// Goodman Logistic Inc. seed data (context doc section 10). Everything here is fictional.
/// Read-only during play. A SQLite-backed seed can replace this class later without touching the rest.
/// </summary>
public sealed class InMemoryLogisticsSeed : ILogisticsSeed
{
    private const int Last = 5;

    public InMemoryLogisticsSeed()
    {
        Warehouses = BuildWarehouses();
        Items = BuildItems();
        Partners = BuildPartners();
        Entries = BuildEntries();
        // The documented shifts use the curated entries and orders below. Keep the optional pool empty
        // so routine generated records do not change stock counts or the 38-point scoring plan.
        PoolEntries = Array.Empty<InventoryEntry>();
        Orders = BuildOrders();
        Checks = BuildChecks();
    }

    public int LastShift => Last;
    public IReadOnlyList<Warehouse> Warehouses { get; }
    public IReadOnlyList<Partner> Partners { get; }
    public IReadOnlyList<CatalogItem> Items { get; }
    public IReadOnlyList<InventoryEntry> Entries { get; }
    public IReadOnlyList<InventoryEntry> PoolEntries { get; }
    public IReadOnlyList<OrderRequest> Orders { get; }
    public IReadOnlyList<InventoryCheck> Checks { get; }

    // Cookware had 900 sets on the shelf before INV-007 dispatched 300 in Shift 1
    public IReadOnlyDictionary<string, int> OpeningStock { get; } = new Dictionary<string, int> { ["GLI-GOOD-6001"] = 900 };

    private static IReadOnlyList<Warehouse> BuildWarehouses() => new[]
    {
        new Warehouse("WH-VAL", "Valenzuela Distribution Center", "Main ambient warehouse"),
        new Warehouse("WH-MUN", "Muntinlupa Cold Storage", "Cold chain, 2 to 6 degrees C"),
        new Warehouse("WH-SBM", "Subic Port Yard", "Port staging for sea cargo"),
    };

    private static IReadOnlyList<CatalogItem> BuildItems() => new[]
    {
        Item("GLI-ELEC-1001", "15.6-inch Business Laptop", "Electronics", "units", 2850000, 2.10m, 50, "Fragile", "High value"),
        Item("GLI-ELEC-1020", "USB-C Charging Cable, 1 m", "Electronics", "units", 9500, 0.08m, 500),
        Item("GLI-ELEC-1050", "Hearth Mini Smart Speaker", "Electronics", "units", 185000, 0.90m, 100, "Fragile"),
        Item("GLI-PACK-2003", "Corrugated Carton, Medium (40 x 30 x 30 cm)", "Packaging", "pcs", 1450, 0.35m, 1000, "Keep dry"),
        Item("GLI-PACK-2010", "Heavy-Duty Packing Tape, 48 mm x 100 m", "Packaging", "rolls", 3800, 0.25m, 500),
        Item("GLI-FOOD-3002", "Highland Strawberries, 1 kg tray", "Perishables", "trays", 18500, 1.00m, 100, "Cold chain", "Perishable"),
        Item("GLI-PART-4010", "Deep Groove Bearing Set 6204-2RS", "Industrial parts", "sets", 31000, 0.16m, 300, "Customs documents required"),
        Item("GLI-MED-5001", "Surgical Face Masks, box of 50", "Medical", "boxes", 22000, 0.45m, 200, "Keep dry"),
        Item("GLI-GOOD-6001", "Stainless Steel Cookware Set (5-piece)", "Household", "sets", 215000, 6.50m, 150, "Heavy"),
    };

    private static CatalogItem Item(string sku, string name, string category, string unit, long centavos, decimal kg, int reorder,
        params string[] handling) => new(sku, name, category, unit, centavos, kg, reorder, handling);

    // Contact details are fictional, on made-up ".example" domains, and masked in the UI by default
    private static IReadOnlyList<Partner> BuildPartners() => new[]
    {
        Partner("Lumina Electronics Ltd.", "Electronics supplier", "Taipei, TW", "TW", true, true, "lumina-electronics.example", "Wei-Ling Chen", "+63 917 555 0141"),
        Partner("Harborlink Freight Co.", "Freight forwarder", "Shenzhen, CN", "CN", true, true, "harborlink-freight.example", "Liang Zhou", "+63 917 555 0172"),
        Partner("Pinewood Packaging Supply", "Packaging supplier", "Cabuyao, Laguna", "PH", true, true, "pinewood-packaging.example", "Rosario Dela Cruz", "+63 917 555 0123"),
        Partner("Sunrise Fresh Produce Coop", "Produce supplier", "La Trinidad, Benguet", "PH", true, true, "sunrise-produce.example", "Eduardo Balanay", "+63 917 555 0188"),
        Partner("Kestrel Industrial Parts", "Industrial parts supplier", "Osaka, JP", "JP", true, true, "kestrel-parts.example", "Haruto Nakamura", "+63 917 555 0156"),
        Partner("Bayanihan Medical Supply", "Medical supplier", "Quezon City", "PH", true, true, "bayanihan-medical.example", "Corazon Villanueva", "+63 917 555 0109"),
        Partner("Marikina Mart Retail Group", "Retail customer", "Marikina City", "PH", false, true, "marikinamart.example", "Joselito Ramos", "+63 917 555 0134"),
        Partner("Davao Gold Grocers", "Grocery customer", "Davao City", "PH", false, true, "davaogold-grocers.example", "Marites Alcantara", "+63 917 555 0165"),
        Partner("Northern Luzon Clinics Network", "Healthcare customer", "Baguio City", "PH", false, true, "nlclinics.example", "Dr. Benjamin Cabrera", "+63 917 555 0147"),
        Partner("TechNest Retail", "Electronics retailer", "Makati City", "PH", false, true, "technest-retail.example", "Patricia Lim", "+63 917 555 0118"),
        Partner("Visayas Industrial Works", "Industrial customer", "Cebu City", "PH", false, true, "visayas-industrial.example", "Ramon Ouano", "+63 917 555 0192"),
        Partner("Pacific Crest Trading", "Unknown buyer", "Navotas City", "PH", false, false, "pacificcrest-trading.example", "Alex Reyes", "+63 917 555 0199"),
    };

    private static Partner Partner(string name, string role, string place, string country, bool inbound, bool verified,
        string domain, string person, string number)
    {
        string local = person.ToLowerInvariant().Replace("dr. ", "").Replace(' ', '.');
        return new Partner(name, role, place, country, inbound, verified, domain, person, number, $"{local}@{domain}");
    }

    // ---------- Inventory entries ----------

    // One state per shift: only the shifts where something changes are listed, quiet shifts carry the previous state forward.
    private static EntryShiftState S(int shift, EntryStatus status, int qty, int? confirmed = null, string? note = null,
        string reason = "", bool near = false, bool today = false) =>
        new(shift, status, qty, confirmed, note, reason, near, today);

    private static IReadOnlyList<EntryShiftState> Carry(params EntryShiftState[] changes)
    {
        var all = new List<EntryShiftState>();
        var ordered = changes.OrderBy(c => c.Shift).ToList();
        for (int shift = ordered[0].Shift; shift <= Last; shift++)
        {
            var change = ordered.FirstOrDefault(c => c.Shift == shift);
            all.Add(change ?? all[^1] with { Shift = shift, Reason = "" });
        }
        return all;
    }

    private static InventoryEntry In(string id, string partner, string from, string wh, string sku, int qty, string? carrier,
        string po, string? shipRef, string lot, string? bin, string[] handling, params EntryShiftState[] changes) =>
        new(id, Direction.Inbound, partner, from, wh, sku, qty, lot, null, wh, bin, carrier, po, shipRef, handling, Carry(changes));

    private static InventoryEntry Out(string id, string partner, string wh, string to, string sku, int qty, string? carrier,
        string so, string? shipRef, string sourceLot, string[] handling, params EntryShiftState[] changes) =>
        new(id, Direction.Outbound, partner, wh, to, sku, qty, null, sourceLot, wh, null, carrier, so, shipRef, handling, Carry(changes));

    private static IReadOnlyList<InventoryEntry> BuildEntries() => new[]
    {
        In("INV-001", "Lumina Electronics Ltd.", "Taipei, TW", "WH-VAL", "GLI-ELEC-1001", 240, "BlueTide Shipping", "PO-2041", "BOL BT-77120", "LUM-2411-A", "B-07-1",
            new[] { "Fragile", "High value" },
            S(1, InTransit, 240, reason: "Shipment in transit"),
            S(2, Arrived, 240, reason: "Arrived at WH-VAL dock, inspection pending"),
            S(3, Stored, 236, 236, "Received 236 of 240. 4 units damaged (crushed carton). Claim filed with carrier.", "Stored; confirmed 236 of 240, 4 damaged"),
            S(5, Stored, 116, 236, reason: "120 units dispatched under INV-011")),

        In("INV-002", "Pinewood Packaging Supply", "Cabuyao, Laguna", "WH-VAL", "GLI-PACK-2003", 5000, "Luzon Express Trucking", "PO-2038", "DR-55102", "PPS-0903", "C-12-3",
            new[] { "Keep dry" },
            S(1, Stored, 5000, 5000, reason: "Opening record"),
            S(4, Stored, 4940, 5000, reason: "Cycle-count adjustment of -60")),

        In("INV-003", "Sunrise Fresh Produce Coop", "La Trinidad, Benguet", "WH-MUN", "GLI-FOOD-3002", 800, "Luzon Express Trucking (refrigerated)", "PO-2043", "DR-55140", "SFP-1103", "CS-02-1",
            new[] { "Cold chain", "Perishable" },
            S(1, Stored, 800, 800, reason: "Opening record"),
            S(3, Stored, 300, 800, "Near expiry. Shelf life ends after Shift 4.", "500 trays dispatched under INV-008; near-expiry warning", near: true),
            S(4, Stored, 300, 800, "Expires today.", "Expires today", today: true),
            S(5, ExpiredWrittenOff, 300, 800, "Expired. 300 trays written off.", "Shelf life ended, written off")),

        In("INV-004", "Kestrel Industrial Parts", "Osaka, JP", "WH-VAL", "GLI-PART-4010", 1200, "SkyBridge Air Cargo", "PO-2046", "AWB 618-40221", "KIP-0722", "D-04-2",
            new[] { "Customs documents required" },
            S(1, Scheduled, 1200, reason: "Scheduled"),
            S(2, InTransit, 1200, reason: "Left origin"),
            S(3, Arrived, 1200, reason: "Arrived, customs inspection"),
            S(4, OnHold, 1200, note: "On hold. Shipment documents do not match the purchase order.", reason: "Documents do not match the purchase order"),
            S(5, Stored, 1200, 1200, "Documents verified. Released to stock.", "Documents verified, released to stock")),

        In("INV-005", "Bayanihan Medical Supply", "Quezon City", "WH-VAL", "GLI-MED-5001", 600, "Luzon Express Trucking", "PO-2035", "DR-54980", "BMS-2209", "A-03-2",
            new[] { "Keep dry" },
            S(1, Stored, 600, 600, reason: "Opening record"),
            S(3, Stored, 350, 600, reason: "250 boxes dispatched under INV-009")),

        In("INV-006", "Harborlink Freight Co.", "Shenzhen, CN", "WH-SBM", "GLI-ELEC-1050", 480, "BlueTide Shipping", "PO-2040", "BOL BT-77133", "HLK-3041", "SBM-Y-05",
            new[] { "Fragile", "Customs documents required" },
            S(1, InTransit, 480, reason: "Shipment in transit"),
            S(2, Arrived, 480, reason: "Arrived at Subic port yard"),
            S(3, Inspected, 480, reason: "Inspected"),
            S(4, Stored, 480, 480, reason: "Stored at WH-SBM")),

        In("INV-010", "Lumina Electronics Ltd.", "Taipei, TW", "WH-VAL", "GLI-ELEC-1020", 3000, "SkyBridge Air Cargo", "PO-2049", "AWB 618-40412", "LUM-2412-B", null,
            Array.Empty<string>(),
            S(2, Scheduled, 3000, reason: "New entry"),
            S(3, InTransit, 3000, reason: "Left origin"),
            S(4, Arrived, 3000, reason: "Arrived"),
            S(5, Inspected, 3000, reason: "Inspected")),

        In("INV-013", "Pinewood Packaging Supply", "Cabuyao, Laguna", "WH-VAL", "GLI-PACK-2010", 2400, "Luzon Express Trucking", "PO-2052", "DR-55233", "PPS-0911", null,
            Array.Empty<string>(),
            S(4, Scheduled, 2400, reason: "New entry"),
            S(5, InTransit, 2400, reason: "Left origin")),

        Out("INV-007", "Marikina Mart Retail Group", "WH-VAL", "Marikina City", "GLI-GOOD-6001", 300, "Luzon Express Trucking", "SO-7710", "DR-OUT-3301", "Opening stock",
            new[] { "Heavy" },
            S(1, Dispatched, 300, 300, reason: "Dispatched"),
            S(2, Delivered, 300, 300, reason: "Delivered"),
            S(4, Archived, 300, 300, reason: "Archived two shifts after delivery (rule R5)")),

        Out("INV-008", "Davao Gold Grocers", "WH-MUN", "Davao City", "GLI-FOOD-3002", 500, "SkyBridge Air Cargo (cold chain)", "SO-7722", "AWB 618-40377", "INV-003",
            new[] { "Cold chain", "Perishable" },
            S(1, PendingPick, 500, reason: "Awaiting pick"),
            S(2, Packed, 500, reason: "Picked and packed"),
            S(3, Dispatched, 500, 500, reason: "Dispatched"),
            S(4, Delivered, 500, 500, reason: "Delivered")),

        Out("INV-009", "Northern Luzon Clinics Network", "WH-VAL", "Baguio City", "GLI-MED-5001", 250, "Luzon Express Trucking", "SO-7725", "DR-OUT-3312", "INV-005",
            new[] { "Keep dry" },
            S(1, PendingPick, 250, reason: "Awaiting pick"),
            S(2, Picked, 250, reason: "Picked"),
            S(3, Dispatched, 250, 250, reason: "Dispatched"),
            S(4, Delivered, 250, 250, reason: "Delivered")),

        Out("INV-011", "TechNest Retail", "WH-VAL", "Makati City", "GLI-ELEC-1001", 120, "Luzon Express Trucking", "SO-7731", "DR-OUT-3340", "INV-001",
            new[] { "Fragile", "High value" },
            S(3, PendingPick, 120, reason: "New entry"),
            S(4, Packed, 120, reason: "Picked and packed"),
            S(5, Dispatched, 120, 120, reason: "Dispatched")),

        Out("INV-012", "Pacific Crest Trading", "WH-VAL", "Navotas City", "GLI-ELEC-1001", 100, null, "SO-7733", null, "INV-001",
            new[] { "Fragile", "High value" },
            S(3, OnHold, 100, note: "Rush request: same-day pickup, payment promised after pickup. Consignee is not on the verified partner list. Do not release.",
                reason: "On hold: unverified consignee")),

        Out("INV-014", "Visayas Industrial Works", "WH-VAL", "Cebu City", "GLI-PART-4010", 400, "Island Hop Cargo", "SO-7740", null, "INV-004",
            new[] { "Customs documents required" },
            S(5, PendingPick, 400, reason: "New entry")),
    };

    // ---------- Orders ----------

    private static OrderRequest Ord(string id, string number, int shift, string company, string sku, string item, int qty, string unit,
        long price, string from, string to, int due, string terms, string? shipRef, string? attachment, OrderTruth? truth) =>
        new(id, number, number.StartsWith("PO") ? OrderType.Purchase : OrderType.Sales, shift, company, sku, item, qty, unit, price,
            from, to, due, terms, shipRef, attachment, truth);

    private static OrderTruth Ok(string entry, string why) => new(entry, Array.Empty<FlagReason>(), true, why);
    private static OrderTruth Bad(string? entry, string why, params FlagReason[] flags) => new(entry, flags, false, why);

    private static IReadOnlyList<OrderRequest> BuildOrders() => new[]
    {
        // Accepted before Shift 1, shown as examples of orders that match the inventory (not scored)
        Ord("ORD-E-01", "PO-2035", 0, "Bayanihan Medical Supply", "GLI-MED-5001", "Surgical Face Masks, box of 50", 600, "boxes", 22000, "Quezon City", "WH-VAL", 0, "Net 30", null, null, null),
        Ord("ORD-E-02", "PO-2038", 0, "Pinewood Packaging Supply", "GLI-PACK-2003", "Corrugated Carton, Medium", 5000, "pcs", 1450, "Cabuyao, Laguna", "WH-VAL", 0, "Net 30", null, null, null),
        Ord("ORD-E-03", "PO-2043", 0, "Sunrise Fresh Produce Coop", "GLI-FOOD-3002", "Highland Strawberries, 1 kg tray", 800, "trays", 18500, "La Trinidad, Benguet", "WH-MUN", 0, "Net 15", null, null, null),
        Ord("ORD-E-04", "SO-7710", 0, "Marikina Mart Retail Group", "GLI-GOOD-6001", "Stainless Steel Cookware Set (5-piece)", 300, "sets", 215000, "WH-VAL", "Marikina City", 0, "Net 30", null, null, null),

        // Shift 1
        Ord("ORD-S1-01", "PO-2041", 1, "Lumina Electronics Ltd.", "GLI-ELEC-1001", "15.6-inch Business Laptop", 240, "units", 2850000, "Taipei, TW", "WH-VAL", 2, "Net 30", null, "order_form.pdf",
            Ok("INV-001", "Company, item, quantity and route all match INV-001.")),
        Ord("ORD-S1-02", "SO-7722", 1, "Davao Gold Grocers", "GLI-FOOD-3002", "Highland Strawberries, 1 kg tray", 500, "trays", 18500, "WH-MUN", "Davao City", 3, "Net 15", null, null,
            Ok("INV-008", "Everything matches INV-008, and 800 trays are on hand.")),
        Ord("ORD-S1-03", "SO-7725", 1, "Northern Luzon Clinics Network", "GLI-MED-5001", "Surgical Face Masks, box of 50", 350, "boxes", 22000, "WH-VAL", "Baguio City", 3, "Net 30", null, null,
            Bad("INV-009", "The order asks for 350 boxes. INV-009 is for 250.", QuantityMismatch)),
        Ord("ORD-S1-04", "SO-7728", 1, "Marikina Mart Retail Group", "GLI-GOOD-6001", "Stainless Steel Cookware Set (5-piece)", 400, "sets", 215000, "WH-VAL", "Marikina City", 3, "Net 30", null, null,
            Bad(null, "No inventory entry has the number SO-7728. Stock exists, but the order was never registered.", OrderNotFound)),

        // Shift 2
        Ord("ORD-S2-01", "PO-2049", 2, "Lumina Electronics Ltd.", "GLI-ELEC-1020", "USB-C Charging Cable, 1 m", 3000, "units", 9500, "Taipei, TW", "WH-VAL", 4, "Net 30", null, null,
            Ok("INV-010", "Everything matches INV-010.")),
        Ord("ORD-S2-02", "PO-2040", 2, "Harbor1ink Freight Co.", "GLI-ELEC-1050", "Hearth Mini Smart Speaker", 480, "units", 185000, "Shenzhen, CN", "WH-SBM", 4, "Net 30", null, null,
            Bad("INV-006", "The order says \"Harbor1ink\" with the digit 1. The partner is \"Harborlink\".", CompanyNameMismatch)),
        Ord("ORD-S2-03", "SO-7722", 2, "Davao Gold Grocers", "GLI-FOOD-3002", "Highland Strawberries, 1 kg tray", 500, "trays", 18500, "WH-MUN", "Davao City", 3, "Net 15", null, null,
            Bad("INV-008", "SO-7722 was already accepted in Shift 1 and is in progress as INV-008.", DuplicateOrder)),

        // Shift 3
        Ord("ORD-S3-01", "SO-7731", 3, "TechNest Retail", "GLI-ELEC-1001", "15.6-inch Business Laptop", 120, "units", 2850000, "WH-VAL", "Makati City", 5, "Net 30", null, null,
            Ok("INV-011", "Everything matches INV-011, and 116 laptops stay available after the reservation.")),
        Ord("ORD-S3-02", "SO-7733", 3, "Pacific Crest Trading", "GLI-ELEC-1001", "15.6-inch Business Laptop", 100, "units", 2850000, "WH-VAL", "Navotas City", 3, "Customer pickup, pay after pickup", null, null,
            Bad("INV-012", "Pacific Crest Trading is not on the partner list and wants to pay after pickup.", UnverifiedCompany, UnusualPaymentTerms)),
        Ord("ORD-S3-03", "SO-7734", 3, "Davao Gold Grocers", "GLI-FOOD-3002", "Highland Strawberries, 1 kg tray", 400, "trays", 18500, "WH-MUN", "Davao City", 4, "Net 15", null, null,
            Bad(null, "No entry has SO-7734, and 400 trays were requested but only 300 are on hand.", OrderNotFound, InsufficientStock)),

        // Shift 4
        Ord("ORD-S4-01", "PO-2052", 4, "Pinewood Packaging Supply", "GLI-PACK-2010", "Heavy-Duty Packing Tape, 48 mm x 100 m", 2400, "rolls", 3800, "Cabuyao, Laguna", "WH-VAL", 5, "Net 30", null, null,
            Ok("INV-013", "Everything matches INV-013.")),
        Ord("ORD-S4-02", "PO-2046", 4, "Kestrel Industrial Parts", "GLI-PART-4010", "Deep Groove Bearing Set 6204-2RS", 1200, "sets", 31000, "Osaka, JP", "WH-VAL", 4, "Net 30", "AWB 618-40220", null,
            Bad("INV-004", "The order quotes AWB 618-40220. INV-004 holds AWB 618-40221.", ShipmentReferenceMismatch)),

        // Shift 5
        Ord("ORD-S5-01", "SO-7740", 5, "Visayas Industrial Works", "GLI-PART-4010", "Deep Groove Bearing Set 6204-2RS", 400, "sets", 31000, "WH-VAL", "Cebu City", 5, "Net 30", null, "SO-7740.pdf",
            Ok("INV-014", "Everything matches INV-014, and 800 sets are available.")),
        Ord("ORD-S5-02", "PO-2054", 5, "Pinewood Packaging Supply", "GLI-PACK-2010", "Heavy-Duty Packing Tape, 48 mm x 100 m", 1000, "rolls", 3800, "Cabuyao, Laguna", "WH-VAL", 5, "Net 30", null, "PO-2054_details.pdf.exe",
            Bad(null, "No entry has PO-2054, and the attachment name ends in .pdf.exe.", OrderNotFound, UnsafeAttachment)),
    };

    private static IReadOnlyList<InventoryCheck> BuildChecks() => new[]
    {
        new InventoryCheck("INV-001", 3, QuantityShortfallOrDamage, "Received 236 of 240 and 4 units were damaged."),
        new InventoryCheck("INV-012", 3, UnverifiedCompany, "The buyer is not on the verified partner list."),
        new InventoryCheck("INV-002", 4, UnexplainedStockAdjustment, "The quantity fell by 60 with no matching movement."),
        new InventoryCheck("INV-003", 4, ExpiringOrExpiredStock, "This perishable stock expires today."),
        new InventoryCheck("INV-004", 4, ShipmentDocumentsOnHold, "The entry is on hold because its documents do not match the purchase order."),
    };
}
