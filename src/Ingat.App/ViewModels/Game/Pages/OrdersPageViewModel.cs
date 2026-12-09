using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Domain.Enums;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>
/// The Orders page: order requests that wait for a decision. The player compares them with the Inventory tab,
/// accepts or denies, optionally flags, and ends the shift. All rules live in <see cref="LogisticsRunService"/>.
/// </summary>
public sealed class OrdersPageViewModel : PageViewModelBase, IDisposable
{
    private const string All = "All", Pending = "Pending", Accepted = "Accepted", Denied = "Denied";

    private readonly LogisticsRunService _logistics;
    private readonly RelayCommand _endShiftCommand;
    private readonly Dictionary<string, OrderRowViewModel> _rowsById = new();
    private string _filter = All;

    public OrdersPageViewModel(LogisticsRunService logistics) : base("Orders")
    {
        _logistics = logistics;

        Rows = new ObservableCollection<OrderRowViewModel>();
        FilterCommand = new RelayCommand(parameter => SelectFilter(parameter as string ?? All));
        _endShiftCommand = new RelayCommand(_ => _logistics.EndShift(), _ => _logistics.CanEndShift);
        ContinueCommand = new RelayCommand(() => _logistics.ContinueToNextShift());

        _logistics.Changed += OnLogisticsChanged;
        Reload();
    }

    public ObservableCollection<OrderRowViewModel> Rows { get; }

    public string ShiftLabel => _logistics.ShiftLabel;

    public string PendingText => _logistics.PendingCount == 0
        ? "Every order has a decision. You can end the shift."
        : $"{_logistics.PendingCount} order(s) still need a decision.";

    public bool IsWorking => _logistics.Phase == RunPhase.Working;
    public bool IsReviewing => _logistics.Phase == RunPhase.ReviewingResults;
    public bool IsComplete => _logistics.Phase == RunPhase.Complete;
    public bool IsEmpty => Rows.Count == 0;

    public bool IsAllSelected => _filter == All;
    public bool IsPendingSelected => _filter == Pending;
    public bool IsAcceptedSelected => _filter == Accepted;
    public bool IsDeniedSelected => _filter == Denied;

    // Shift results, shown after End shift and before the lists update
    public ShiftResultDto? Result => IsReviewing ? _logistics.LastResult : null;
    public string ResultTitle => Result is null ? "" : $"Shift {Result.Shift} results";
    public string ResultScoreText => Result is null ? "" : $"{Result.Points} of {Result.MaxPoints} points";
    public IReadOnlyList<ScoredItemDto> ResultItems => Result?.Items ?? Array.Empty<ScoredItemDto>();
    public string ContinueText => Result?.IsFinalShift == true ? "See final score" : "Start next shift";

    // Final summary after the last shift
    public string FinalScoreText => $"Final score: {_logistics.Summary.Points} of {_logistics.Summary.MaxPoints}";
    public IReadOnlyList<string> ShiftScoreLines =>
        _logistics.Summary.Shifts.Select(s => $"Shift {s.Shift}: {s.Points} of {s.MaxPoints}").ToList();

    public ICommand FilterCommand { get; }
    public ICommand EndShiftCommand => _endShiftCommand;
    public ICommand ContinueCommand { get; }

    // Back to "All" with every panel closed. Decisions and flags stay.
    public override void Refresh()
    {
        _filter = All;
        foreach (var row in _rowsById.Values)
        {
            row.IsDetailsOpen = false;
            row.IsFlagPanelOpen = false;
        }
        Reload();
    }

    public void Dispose() => _logistics.Changed -= OnLogisticsChanged;

    private void OnLogisticsChanged() => Reload();

    private void SelectFilter(string filter)
    {
        _filter = filter;
        Reload();
    }

    private void Decide(OrderRowViewModel row, bool accept) => _logistics.Decide(row.Order.Id, accept);

    private void Flag(OrderRowViewModel row, FlagReason reason) => _logistics.ToggleFlag(RecordKind.Order, row.Order.Id, reason);

    private void Reload()
    {
        OrderStatus? status = _filter switch
        {
            Pending => OrderStatus.PendingReview,
            Accepted => OrderStatus.Accepted,
            Denied => OrderStatus.Denied,
            _ => null
        };

        var orders = _logistics.GetOrders(status);
        var rows = new List<OrderRowViewModel>();
        foreach (var order in orders)
        {
            if (_rowsById.TryGetValue(order.Id, out var row)) row.Update(order);
            else _rowsById[order.Id] = row = new OrderRowViewModel(order, Decide, Flag);
            rows.Add(row);
        }

        Rows.Clear();
        foreach (var row in rows) Rows.Add(row);

        _endShiftCommand.RaiseCanExecuteChanged();
        foreach (var name in new[]
        {
            nameof(ShiftLabel), nameof(PendingText), nameof(IsWorking), nameof(IsReviewing), nameof(IsComplete), nameof(IsEmpty),
            nameof(IsAllSelected), nameof(IsPendingSelected), nameof(IsAcceptedSelected), nameof(IsDeniedSelected),
            nameof(Result), nameof(ResultTitle), nameof(ResultScoreText), nameof(ResultItems), nameof(ContinueText),
            nameof(FinalScoreText), nameof(ShiftScoreLines)
        })
            OnPropertyChanged(name);
    }
}
