using Ingat.Application.DTOs;
using Ingat.Application.Interfaces;
using Ingat.Application.Validation;
using Ingat.Domain.Entities;
using Ingat.Domain.Enums;
using Ingat.Domain.ValueObjects;

namespace Ingat.Application.Services;

/// <summary>
/// One run of the logistics part of the game: the current shift, the player's decisions and flags, and scoring.
/// Decisions and flags are kept here, separate from the seed data, and never change the inventory (rule R8).
/// </summary>
public sealed class LogisticsRunService
{
    public const string AllDirections = "All directions";
    public const string AllStatuses = "All statuses";
    public const string AllWarehouses = "All warehouses";
    public const string AllCounterparties = "All counterparties";

    // An order with real discrepancies forgives one extra flag, because over-reporting is a safe habit
    private const int ExtraFlagsAllowed = 1;

    private static readonly string[] Weekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };

    private sealed record Decision(bool Accepted, int Shift);
    private sealed record FlagRecord(RecordKind Kind, string RecordId, FlagReason Reason, int Shift);

    private readonly ILogisticsSeed _seed;
    private readonly InventoryProjection _inventory;
    private readonly Dictionary<string, string> _orderNumberByEntry;
    private readonly int? _randomSeed;
    private readonly Dictionary<string, Decision> _decisions = new();
    private readonly List<FlagRecord> _flags = new();
    private readonly List<ShiftResultDto> _results = new();
    private Random _random;
    private IReadOnlyList<OrderRequest> _ordersForRun;

    public LogisticsRunService(ILogisticsSeed seed, int? randomSeed = null)
    {
        _seed = seed;
        _randomSeed = randomSeed;
        _random = CreateRandom();
        _inventory = new InventoryProjection(seed);
        _orderNumberByEntry = seed.Entries.Concat(seed.PoolEntries).ToDictionary(e => e.Id, e => e.OrderNumber);
        CurrentShift = 1;
        _ordersForRun = DrawOrdersForRun();
    }

    /// <summary>Raised after anything the pages show has changed.</summary>
    public event Action? Changed;

    /// <summary>Goes up by one every time a new run starts, so other services know to start over too.</summary>
    public int RunNumber { get; private set; }

    public int CurrentShift { get; private set; }
    public int LastShift => _seed.LastShift;
    public RunPhase Phase { get; private set; } = RunPhase.Working;

    public string ShiftLabel
    {
        get
        {
            if (Phase == RunPhase.Complete) return "Run complete";
            var day = Weekdays[Math.Min(CurrentShift - 1, Weekdays.Length - 1)];
            return $"Shift {CurrentShift} of {LastShift} - {day}";
        }
    }

    /// <summary>The flag reasons that become available in the current shift.</summary>
    public IReadOnlyList<FlagReasonInfo> NewFlagReasons =>
        FlagCatalog.All.Where(f => f.UnlockShift == CurrentShift).ToList();

    /// <summary>Starts a new run at the opening state of Shift 1.</summary>
    public void Reset()
    {
        _decisions.Clear();
        _flags.Clear();
        _results.Clear();
        CurrentShift = 1;
        Phase = RunPhase.Working;
        RunNumber++;
        _random = CreateRandom();
        _ordersForRun = DrawOrdersForRun();
        Changed?.Invoke();
    }

    // ---------- Orders ----------

    /// <summary>Orders visible now (earlier accepted ones and everything received up to this shift), newest shift first.</summary>
    public IReadOnlyList<OrderDto> GetOrders(OrderStatus? status = null) =>
        _ordersForRun
            .Select((o, index) => (o, index))
            .Where(x => x.o.ReceivedShift <= CurrentShift)
            .OrderByDescending(x => x.o.ReceivedShift)
            .ThenBy(x => x.index)
            .Select(x => ToDto(x.o))
            .Where(o => status is null || o.Status == status)
            .ToList();

    public int PendingCount => _ordersForRun.Count(o => IsDecidable(o) && !_decisions.ContainsKey(o.Id));

    public bool CanEndShift => Phase == RunPhase.Working && PendingCount == 0;

    /// <summary>Accept or deny a pending order. A decision is final (rule R9).</summary>
    public bool Decide(string orderId, bool accept)
    {
        var order = _ordersForRun.FirstOrDefault(o => o.Id == orderId);
        if (Phase != RunPhase.Working || order is null || !IsDecidable(order) || _decisions.ContainsKey(orderId)) return false;

        _decisions[orderId] = new Decision(accept, CurrentShift);
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// Puts an order next to the inventory entry that has its order number, row by row. Differences are not marked:
    /// spotting them is the player's job. Returns null for an order that has not arrived yet.
    /// </summary>
    public OrderComparisonDto? CompareOrder(string orderId)
    {
        var order = _ordersForRun.FirstOrDefault(o => o.Id == orderId);
        if (order is null || order.ReceivedShift > CurrentShift) return null;

        var entry = _seed.Entries.Concat(_seed.PoolEntries).FirstOrDefault(e => e.OrderNumber == order.OrderNumber);
        var entryDto = entry is null ? null : _inventory.Find(entry.Id, CurrentShift);
        bool found = entry is not null && entryDto is not null;

        string summary = found
            ? $"Found {entry!.Id} in the inventory."
            : $"No inventory entry has the order number {order.OrderNumber}.";

        return new OrderComparisonDto(ToDto(order), found, found ? entry!.Id : null, summary,
            BuildComparisonRows(order, found ? entry : null, found ? entryDto : null));
    }

    // ---------- Inventory ----------

    public IReadOnlyList<InventoryEntryDto> GetEntries(InventoryFilter? filter = null)
    {
        filter ??= InventoryFilter.None;
        var pending = PendingOrderNumbers();
        return _inventory.ActiveEntries(CurrentShift)
            .Select(e => WithFlags(e, pending))
            .Where(e => Matches(filter, e))
            .ToList();
    }

    public InventoryEntryDto? FindEntry(string entryId)
    {
        var entry = _inventory.Find(entryId, CurrentShift);
        return entry is null ? null : WithFlags(entry, PendingOrderNumbers());
    }

    public IReadOnlyList<StockLineDto> GetStockSummary() => _inventory.StockSummary(CurrentShift);

    public IReadOnlyList<InventoryEntryDto> GetArchivedEntries() => _inventory.ArchivedEntries(CurrentShift);

    public IReadOnlyList<ChangeLineDto> GetChangeHistory() => _inventory.ChangeHistory(CurrentShift);

    public ContactDto GetContact(string partnerName, bool reveal) => _inventory.GetContact(partnerName, reveal);

    public InventoryFilterOptions GetFilterOptions()
    {
        var active = _inventory.ActiveEntries(CurrentShift);
        return new InventoryFilterOptions(
            new[] { AllDirections, "Inbound", "Outbound" },
            new[] { AllStatuses }.Concat(active.OrderBy(e => e.Status).Select(e => e.StatusText).Distinct()).ToList(),
            new[] { AllWarehouses }.Concat(_seed.Warehouses.Select(w => w.Code)).ToList(),
            new[] { AllCounterparties }.Concat(active.Select(e => e.Counterparty).Distinct().OrderBy(n => n)).ToList());
    }

    // ---------- Flags ----------

    public IReadOnlyList<FlagStateDto> GetFlags(RecordKind kind, string recordId) =>
        _flags.Where(f => f.Kind == kind && f.RecordId == recordId)
              .Select(f => new FlagStateDto(f.Reason, IsLocked(f))).ToList();

    /// <summary>
    /// Adds the flag, or removes it if it is already there. Reasons the player has not met yet are refused,
    /// and flags are locked once their shift ends (rule R9).
    /// </summary>
    public bool ToggleFlag(RecordKind kind, string recordId, FlagReason reason)
    {
        if (Phase != RunPhase.Working || !FlagCatalog.Applies(kind, reason) ||
            !FlagCatalog.IsAvailable(reason, CurrentShift) || !CanFlag(kind, recordId)) return false;

        var existing = _flags.FirstOrDefault(f => f.Kind == kind && f.RecordId == recordId && f.Reason == reason);
        if (existing is not null)
        {
            if (IsLocked(existing)) return false;
            _flags.Remove(existing);
        }
        else
        {
            _flags.Add(new FlagRecord(kind, recordId, reason, CurrentShift));
        }

        Changed?.Invoke();
        return true;
    }

    // ---------- Shift flow ----------

    /// <summary>Closes the shift once every pending order has a decision. Returns the shift results; lists refresh on Continue.</summary>
    public ShiftResultDto? EndShift()
    {
        if (!CanEndShift) return null;

        var items = ScoreCurrentShift();

        var result = new ShiftResultDto(CurrentShift, items, CurrentShift == LastShift);
        _results.Add(result);
        Phase = RunPhase.ReviewingResults;
        Changed?.Invoke();
        return result;
    }

    // The scored items of the current shift, without closing it
    private List<ScoredItemDto> ScoreCurrentShift()
    {
        var items = new List<ScoredItemDto>();
        foreach (var order in _ordersForRun.Where(o => o.ReceivedShift == CurrentShift && o.Truth is not null && _decisions.ContainsKey(o.Id)))
            items.Add(ScoreOrder(order));
        foreach (var check in _seed.Checks.Where(c => c.VisibleShift == CurrentShift))
            items.Add(ScoreCheck(check));
        return items;
    }

    /// <summary>Points the current shift has earned so far (orders and inventory checks). Used by the daily report.</summary>
    public int PreviewShiftPoints() => ScoreCurrentShift().Sum(i => i.Points);
    public int PreviewShiftMaxPoints() => ScoreCurrentShift().Count * 2;

    /// <summary>How many of this shift's orders have a decision, and how many there are.</summary>
    public (int Done, int Total) OrderProgress()
    {
        var orders = _ordersForRun.Where(IsDecidable).ToList();
        return (orders.Count(o => _decisions.ContainsKey(o.Id)), orders.Count);
    }

    /// <summary>Suspicious orders (the hidden truth says deny) received in a shift, and how many of them were accepted.</summary>
    public (int Total, int Accepted) OrderThreats(int shift)
    {
        var suspicious = _ordersForRun
            .Where(o => o.ReceivedShift == shift && o.Truth is not null && !o.Truth.ShouldAccept).ToList();
        return (suspicious.Count, suspicious.Count(o => _decisions.TryGetValue(o.Id, out var d) && d.Accepted));
    }

    public ShiftResultDto? LastResult => _results.Count == 0 ? null : _results[^1];

    /// <summary>After the results: the lists update and the next shift starts, or the run ends.</summary>
    public void ContinueToNextShift()
    {
        if (Phase != RunPhase.ReviewingResults) return;

        if (CurrentShift >= LastShift) Phase = RunPhase.Complete;
        else
        {
            CurrentShift++;
            Phase = RunPhase.Working;
        }
        Changed?.Invoke();
    }

    public RunSummaryDto Summary =>
        new(_results.Sum(r => r.Points), _results.Sum(r => r.MaxPoints), _results.ToList());

    // ---------- Scoring (section 8) ----------

    private ScoredItemDto ScoreOrder(OrderRequest order)
    {
        var truth = order.Truth!;
        var decision = _decisions[order.Id];
        var actual = FlagReasonsOf(RecordKind.Order, order.Id);
        var expected = truth.Discrepancies.ToHashSet();

        int missing = expected.Count(r => !actual.Contains(r));
        int extra = actual.Count(r => !expected.Contains(r));
        int allowedExtra = expected.Count > 0 ? ExtraFlagsAllowed : 0;
        bool flagsOk = missing == 0 && extra <= allowedExtra;

        string action = $"{(decision.Accepted ? "Accepted" : "Denied")}; flags: {Describe(actual)}";
        string flagNote = $"Expected flags: {Describe(expected)}. You flagged: {Describe(actual)}.";

        if (decision.Accepted && !truth.ShouldAccept)
            return new(order.OrderNumber, "Order", action, Rating.Unsafe,
                $"This order should have been denied. {truth.Explanation} {flagNote}");

        if (!decision.Accepted && truth.ShouldAccept)
            return new(order.OrderNumber, "Order", action, Rating.Acceptable,
                $"This order was legitimate and should have been accepted. Denying a real order blocks real business. {truth.Explanation}");

        if (flagsOk)
        {
            if (extra > 0) action += " (one extra flag is allowed)";
            return new(order.OrderNumber, "Order", action, Rating.Best, null);
        }

        string problem = missing > 0
            ? "The decision was right, but a flag was missing."
            : "The decision was right, but you flagged problems that are not there.";
        return new(order.OrderNumber, "Order", action, Rating.Acceptable, $"{problem} {flagNote} {truth.Explanation}");
    }

    private ScoredItemDto ScoreCheck(InventoryCheck check)
    {
        var actual = FlagReasonsOf(RecordKind.InventoryEntry, check.EntryId);
        var expectedInfo = FlagCatalog.Get(check.ExpectedFlag);
        string action = $"flags: {Describe(actual)}";

        if (actual.Contains(check.ExpectedFlag))
            return new(check.EntryId, "Inventory check", action, Rating.Best, null);

        string correction = actual.Count == 0
            ? $"You did not flag this entry. Expected flag: {expectedInfo.Label}. {check.Condition}"
            : $"You flagged this entry with a different reason. Expected flag: {expectedInfo.Label}. {check.Condition}";
        return new(check.EntryId, "Inventory check", action, Rating.Acceptable, correction);
    }

    // ---------- Helpers ----------

    private bool IsDecidable(OrderRequest o) => !o.IsEarlier && o.ReceivedShift == CurrentShift;

    private Random CreateRandom() => _randomSeed is null
        ? new Random()
        : new Random(unchecked(_randomSeed.Value + RunNumber));

    private IReadOnlyList<OrderRequest> DrawOrdersForRun()
    {
        var selected = _seed.Orders.Where(order => order.IsEarlier).ToList();

        for (int shift = 1; shift <= LastShift; shift++)
        {
            var candidates = _seed.Orders
                .Where(order => !order.IsEarlier && order.ReceivedShift == shift)
                .OrderBy(_ => _random.Next())
                .ToList();
            int wanted = Math.Min(_random.Next(3, 6), candidates.Count);
            var chosen = new List<OrderRequest>();

            var legitimate = candidates.FirstOrDefault(order => order.Truth?.ShouldAccept == true);
            var suspicious = candidates.FirstOrDefault(order => order.Truth?.ShouldAccept == false);
            if (legitimate is not null) chosen.Add(legitimate);
            if (suspicious is not null && chosen.Count < wanted) chosen.Add(suspicious);
            chosen.AddRange(candidates.Where(order => !chosen.Contains(order)).Take(wanted - chosen.Count));
            selected.AddRange(chosen);
        }

        return selected;
    }

    private bool IsLocked(FlagRecord f) => f.Shift < CurrentShift || Phase != RunPhase.Working;

    private bool CanFlag(RecordKind kind, string recordId) =>
        kind == RecordKind.Order
            ? _ordersForRun.Any(o => o.Id == recordId && IsDecidable(o))
            : _inventory.Find(recordId, CurrentShift) is not null;

    private HashSet<FlagReason> FlagReasonsOf(RecordKind kind, string id) =>
        _flags.Where(f => f.Kind == kind && f.RecordId == id).Select(f => f.Reason).ToHashSet();

    private static string Describe(IEnumerable<FlagReason> reasons)
    {
        var labels = reasons.OrderBy(r => r).Select(r => FlagCatalog.Get(r).Label).ToList();
        return labels.Count == 0 ? "none" : string.Join(", ", labels);
    }

    // The order numbers of the orders that wait for a decision right now
    private HashSet<string> PendingOrderNumbers() =>
        _ordersForRun
            .Where(o => IsDecidable(o) && !_decisions.ContainsKey(o.Id))
            .Select(o => o.OrderNumber)
            .ToHashSet(StringComparer.Ordinal);

    // Adds the player's flags and marks the entry if an order with its number is waiting for a decision
    private InventoryEntryDto WithFlags(InventoryEntryDto entry, HashSet<string> pendingOrderNumbers)
    {
        string orderNumber = _orderNumberByEntry.GetValueOrDefault(entry.Id, "");
        return entry with
        {
            Flags = GetFlags(RecordKind.InventoryEntry, entry.Id),
            OrderNumber = orderNumber,
            IsLinkedToPendingOrder = orderNumber.Length > 0 && pendingOrderNumbers.Contains(orderNumber)
        };
    }

    private static bool Matches(InventoryFilter f, InventoryEntryDto e) =>
        (IsAll(f.Direction) || e.DirectionText == f.Direction) &&
        (IsAll(f.Status) || e.StatusText == f.Status) &&
        (IsAll(f.Warehouse) || e.Warehouse == f.Warehouse) &&
        (IsAll(f.Counterparty) || e.Counterparty == f.Counterparty) &&
        (!f.FlaggedOnly || e.IsFlagged);

    private static bool IsAll(string? value) => string.IsNullOrEmpty(value) || value.StartsWith("All ", StringComparison.Ordinal);

    // The rows of the side-by-side check. The inventory side shows a dash where there is no matching entry.
    private IReadOnlyList<ComparisonRowDto> BuildComparisonRows(OrderRequest order, InventoryEntry? entry, InventoryEntryDto? dto)
    {
        var item = entry is null ? null : _seed.Items.FirstOrDefault(i => i.Sku == entry.Sku);

        string FromEntry(Func<InventoryEntry, InventoryEntryDto, string> pick) =>
            entry is null || dto is null ? "—" : pick(entry, dto);

        string orderType = order.Type == OrderType.Purchase ? "Purchase order (inbound)" : "Sales order (outbound)";

        var rows = new List<ComparisonRowDto>
        {
            new("Order number", order.OrderNumber, FromEntry((e, _) => e.OrderNumber)),
            new("Type", orderType,
                FromEntry((e, _) => e.Direction == Direction.Inbound ? "Purchase order (inbound)" : "Sales order (outbound)")),
            new("Company", order.Company, FromEntry((e, _) => e.Counterparty)),
            new("Partner list", "—", FromEntry((_, d) => d.CounterpartyVerified ? "Verified partner" : "Unverified")),
            new("Item", $"{order.ItemName} ({order.Sku})", FromEntry((_, d) => d.ItemText)),
            new("Quantity", $"{order.Quantity:N0} {order.Unit}",
                FromEntry((e, _) => $"{e.OrderedQuantity:N0} {item?.Unit ?? ""}".Trim())),
            new("Unit price", Money.Format(order.UnitPriceCentavos),
                FromEntry((_, _) => item is null ? "—" : Money.Format(item.UnitValueCentavos))),
            new("Route", $"{order.ShipFrom} → {order.ShipTo}", FromEntry((e, _) => $"{e.Origin} → {e.Destination}")),
            new("Shipment reference", order.ShipmentReference ?? "—", FromEntry((e, _) => e.ShipmentReference ?? "—")),
            new("Attachment", order.Attachment ?? "—", "—"),
        };

        // Only goods leaving the warehouse need stock
        if (order.Type != OrderType.Purchase) rows.Add(StockRow(order, entry));

        return rows;
    }

    private ComparisonRowDto StockRow(OrderRequest order, InventoryEntry? entry)
    {
        string requested = $"{order.Quantity:N0} {order.Unit} requested";
        var line = _inventory.StockSummary(CurrentShift).FirstOrDefault(s => s.Sku == order.Sku);
        if (line is null) return new("Stock", requested, "—");

        // Goods that this order's own entry already reserves are still free for this order
        int reservedByThisOrder = 0;
        var state = entry?.StateAt(CurrentShift);
        if (state is not null && (state.Status is EntryStatus.PendingPick or EntryStatus.Picked or EntryStatus.Packed))
            reservedByThisOrder = state.Quantity;

        int free = line.Available + reservedByThisOrder;
        return new("Stock", requested, $"{free:N0} {line.Unit} free ({line.OnHand:N0} on hand)");
    }

    private OrderDto ToDto(OrderRequest o)
    {
        OrderStatus status;
        int? decidedIn = null;
        if (o.IsEarlier) status = OrderStatus.Accepted;
        else if (_decisions.TryGetValue(o.Id, out var d))
        {
            status = d.Accepted ? OrderStatus.Accepted : OrderStatus.Denied;
            decidedIn = d.Shift;
        }
        else status = OrderStatus.PendingReview;

        bool pending = status == OrderStatus.PendingReview;
        return new OrderDto(
            o.Id, o.OrderNumber, o.Type, StatusLabels.Of(o.Type), o.ReceivedShift, o.Company, o.Sku, o.ItemName,
            $"{o.Quantity:N0} {o.Unit}", Money.Format(o.UnitPriceCentavos), $"{o.ShipFrom} → {o.ShipTo}",
            o.RequiredByShift, o.Terms, o.ShipmentReference, o.Attachment, status, StatusLabels.Of(status), decidedIn,
            o.IsEarlier, Phase == RunPhase.Working && pending && IsDecidable(o),
            Phase == RunPhase.Working && IsDecidable(o), GetFlags(RecordKind.Order, o.Id));
    }
}