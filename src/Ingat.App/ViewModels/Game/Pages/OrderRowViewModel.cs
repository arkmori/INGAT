using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.ViewModels.Shared;
using Ingat.Application.DTOs;
using Ingat.Domain.Enums;
using Ingat.App.ViewModels.Tutorial;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>One order on the Orders page, with its buttons and the panels that open under it.</summary>
public sealed class OrderRowViewModel : ViewModelBase
{
    private OrderDto _order;
    private bool _isDetailsOpen;
    private bool _isFlagPanelOpen;
    private readonly bool _isFirstOrder;

    public OrderRowViewModel(
        OrderDto order,
        int currentShift,
        Action<OrderRowViewModel, bool> onDecide,
        Action<OrderRowViewModel, FlagReason> onFlag,
        Action<OrderRowViewModel> onCheck,
        bool isFirstOrder = false)
    {
        _order = order;
        _isFirstOrder = isFirstOrder;
        FlagOptions = FlagOptionViewModel.Create(RecordKind.Order, reason => onFlag(this, reason));
        AcceptCommand = new RelayCommand(() => onDecide(this, true));
        DenyCommand = new RelayCommand(() => onDecide(this, false));
        CheckCommand = new RelayCommand(() => onCheck(this));
        ToggleDetailsCommand = new RelayCommand(() => IsDetailsOpen = !IsDetailsOpen);
        ToggleFlagPanelCommand = new RelayCommand(() => IsFlagPanelOpen = !IsFlagPanelOpen);
        Update(order, currentShift);
    }

    public OrderDto Order { get => _order; private set => SetProperty(ref _order, value); }
    public string? TutorialId => _isFirstOrder ? TutorialIds.FirstOrderCheck : null;

    public ObservableCollection<FlagOptionViewModel> FlagOptions { get; }

    public bool IsDetailsOpen { get => _isDetailsOpen; set => SetProperty(ref _isDetailsOpen, value); }
    public bool IsFlagPanelOpen { get => _isFlagPanelOpen; set => SetProperty(ref _isFlagPanelOpen, value); }

    public bool IsPending => Order.Status == OrderStatus.PendingReview;
    public bool IsCorrectlyHandled => Order.WasHandledCorrectly;
    public bool IsAccepted => Order.Status == OrderStatus.Accepted;
    public bool IsDenied => Order.Status == OrderStatus.Denied;

    public bool HasFlags => Order.Flags.Count > 0;
    public string FlagSummary => $"Flagged by you: {FlagOptionViewModel.Describe(Order.Flags)}";

    public string ReceivedText => Order.IsEarlier ? "Before Shift 1" : $"Shift {Order.ReceivedShift}";
    public string RequiredByText => Order.IsEarlier ? "—" : $"Shift {Order.RequiredByShift}";

    public IReadOnlyList<FieldDto> DetailFields =>
        new List<FieldDto>
        {
            new("Item", $"{Order.ItemName} ({Order.Sku})"),
            new("Received", ReceivedText),
            new("Required by", RequiredByText),
            new("Terms", Order.Terms),
            new("Shipment reference", Order.ShipmentReference ?? "—"),
            new("Attachment", Order.Attachment ?? "—"),
            new("Decided in", Order.DecidedInShift is null ? (Order.IsEarlier ? "Before Shift 1" : "Not yet") : $"Shift {Order.DecidedInShift}"),
        };

    public ICommand AcceptCommand { get; }
    public ICommand DenyCommand { get; }
    public ICommand CheckCommand { get; }
    public ICommand ToggleDetailsCommand { get; }
    public ICommand ToggleFlagPanelCommand { get; }

    // Takes the newest data for this order. The row keeps its open panels.
    public void Update(OrderDto order, int currentShift)
    {
        Order = order;
        if (order.WasHandledCorrectly)
        {
            IsDetailsOpen = false;
            IsFlagPanelOpen = false;
        }
        foreach (var option in FlagOptions) option.Update(order.Flags, order.CanFlag, currentShift);

        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(IsCorrectlyHandled));
        OnPropertyChanged(nameof(IsAccepted));
        OnPropertyChanged(nameof(IsDenied));
        OnPropertyChanged(nameof(HasFlags));
        OnPropertyChanged(nameof(FlagSummary));
        OnPropertyChanged(nameof(ReceivedText));
        OnPropertyChanged(nameof(RequiredByText));
        OnPropertyChanged(nameof(DetailFields));
    }
}
