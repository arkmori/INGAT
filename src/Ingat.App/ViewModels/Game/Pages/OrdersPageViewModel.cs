using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Threading;
using Ingat.App.Services;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Domain.Enums;
using Ingat.App.ViewModels.Tutorial;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>One line of the Shift 1 walkthrough. The current one is shown in bold.</summary>
public sealed record TutorialStepItem(string Text, bool IsCurrent);

/// <summary>
/// The Orders page: order requests that wait for a decision. The player checks each one against the inventory,
/// accepts or denies, optionally flags, and ends the shift. All rules live in <see cref="LogisticsRunService"/>.
/// </summary>
public sealed class OrdersPageViewModel : PageViewModelBase, IDisposable
{
    private const string All = "All", Pending = "Pending", Accepted = "Accepted", Denied = "Denied";

    private readonly LogisticsRunService _logistics;
    private readonly ISoundEffects _sfx;
    private readonly IShiftCompletePresenter _shiftScreen;
    private readonly ShiftObjectivesService? _objectives;
    private readonly ITutorialEvents _tutorial;
    private readonly RelayCommand _endShiftCommand;
    private readonly Dictionary<string, OrderRowViewModel> _rowsById = new();
    private string _filter = All;
    private string _threatFeedbackText = "";
    private DispatcherTimer? _feedbackTimer;
    private OrderCheckViewModel? _check;

    public OrdersPageViewModel(LogisticsRunService logistics, ISoundEffects? sfx = null,
        IShiftCompletePresenter? shiftScreen = null, ShiftObjectivesService? objectives = null,
        ITutorialEvents? tutorial = null) : base("Orders")
    {
        _logistics = logistics;
        _sfx = sfx ?? new NullSoundEffects();
        _shiftScreen = shiftScreen ?? new NullShiftCompletePresenter();
        _objectives = objectives;
        _tutorial = tutorial ?? NullTutorialEvents.Instance;

        Rows = new ObservableCollection<OrderRowViewModel>();
        FilterCommand = new RelayCommand(parameter => SelectFilter(parameter as string ?? All));
        _endShiftCommand = new RelayCommand(_ => EndShift(), _ => _logistics.CanEndShift && (_objectives?.HasReport ?? true));
        ContinueCommand = new RelayCommand(ContinueToNextShift);

        _logistics.Changed += OnLogisticsChanged;
        if (_objectives is not null) _objectives.Changed += OnObjectivesChanged;
        Reload();
    }

    public ObservableCollection<OrderRowViewModel> Rows { get; }

    public string ShiftLabel => _logistics.ShiftLabel;

    public string PendingText => _logistics.PendingCount > 0
        ? $"{_logistics.PendingCount} order(s) still need a decision."
        : _objectives is not null && !_objectives.HasReport
            ? "Generate the daily report before ending the shift."
            : "Every order has a decision. You can end the shift.";

    public string ThreatFeedbackText
    {
        get => _threatFeedbackText;
        private set
        {
            if (!SetProperty(ref _threatFeedbackText, value)) return;
            OnPropertyChanged(nameof(HasThreatFeedback));
        }
    }

    public bool HasThreatFeedback => ThreatFeedbackText.Length > 0;

    public bool IsWorking => _logistics.Phase == RunPhase.Working;
    public bool IsReviewing => _logistics.Phase == RunPhase.ReviewingResults;
    public bool IsComplete => _logistics.Phase == RunPhase.Complete;
    public bool IsEmpty => Rows.Count == 0;

    public bool IsAllSelected => _filter == All;
    public bool IsPendingSelected => _filter == Pending;
    public bool IsAcceptedSelected => _filter == Accepted;
    public bool IsDeniedSelected => _filter == Denied;

    // The side-by-side check of one order. Null while the player is looking at the list.
    public OrderCheckViewModel? Check
    {
        get => _check;
        private set
        {
            if (SetProperty(ref _check, value)) NotifyScreen();
        }
    }

    public bool IsChecking => Check is not null;
    public bool IsListVisible => IsWorking && !IsChecking;
    public bool IsCheckVisible => IsWorking && IsChecking;

    // Flag reasons the player meets for the first time in this shift
    public string NewReasonsText
    {
        get
        {
            var labels = _logistics.NewFlagReasons.Select(f => f.Label).ToList();
            return labels.Count == 0 ? "" : $"New flag reasons this shift: {string.Join(", ", labels)}.";
        }
    }

    public bool HasNewReasons => IsWorking && NewReasonsText.Length > 0;

    // Mane-san's walkthrough in Shift 1. The step in bold follows what the player is doing.
    public bool IsTutorialVisible => IsWorking && _logistics.CurrentShift == 1;

    public IReadOnlyList<TutorialStepItem> TutorialSteps
    {
        get
        {
            string first = Rows.FirstOrDefault(r => r.Order.CanDecide)?.Order.OrderNumber ?? "the first order";
            int current = IsChecking
                ? 2
                : Rows.Any(r => r.Order.DecidedInShift == _logistics.CurrentShift) ? 3 : 1;

            return new[]
            {
                new TutorialStepItem($"1. Pick an order and click Check in inventory. Start with {first}.", current == 1),
                new TutorialStepItem("2. Read both columns: the order is on the left, the warehouse record is on the right. If every row agrees, click Accept.", current == 2),
                new TutorialStepItem("3. If a row is different, or the order is missing, click Deny and flag the reason. Decide every order, finish the other objectives, generate the daily report, then end the shift.", current == 3),
            };
        }
    }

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
        _check = null;
        foreach (var row in _rowsById.Values)
        {
            row.IsDetailsOpen = false;
            row.IsFlagPanelOpen = false;
        }
        Reload();
    }

    public void Dispose()
    {
        _feedbackTimer?.Stop();
        _logistics.Changed -= OnLogisticsChanged;
        if (_objectives is not null) _objectives.Changed -= OnObjectivesChanged;
    }

    private void OnLogisticsChanged() => Reload();

    private void OnObjectivesChanged()
    {
        _endShiftCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(PendingText));
    }

    private void SelectFilter(string filter)
    {
        _filter = filter;
        Reload();
    }

    // A decision made in the check screen takes the player back to the list
    private void Decide(OrderRowViewModel row, bool accept)
    {
        ShowFeedback("");
        if (!_logistics.Decide(row.Order.Id, accept)) return;
        _tutorial.Report(TutorialEvent.OrderDecisionMade);
        var score = _logistics.GetOrderDecisionScore(row.Order.Id);
        if (score?.Correction is not null)
        {
            ShowFeedback($"Incorrect decision. {score.Correction}");
            _sfx.PlayIncorrect();
        }
        else
        {
            ShowThreatThwartedFeedback(row, false);
        }
        if (ReferenceEquals(Check?.Row, row)) Check = null;
    }

    // Flagging an order puts a mark on it: the "put down" sound
    private void Flag(OrderRowViewModel row, FlagReason reason)
    {
        bool wasCorrect = row.IsCorrectlyHandled;
        if (!_logistics.ToggleFlag(RecordKind.Order, row.Order.Id, reason)) return;
        _sfx.PlayPutDown();
        ShowThreatThwartedFeedback(row, wasCorrect);
    }

    private void ShowThreatThwartedFeedback(OrderRowViewModel row, bool wasCorrect)
    {
        if (wasCorrect || !row.IsCorrectlyHandled || !row.IsDenied) return;
        ShowFeedback($"Threat thwarted. You correctly denied {row.Order.OrderNumber}.");
        _sfx.PlayCorrect();
    }

    private void ShowFeedback(string message)
    {
        _feedbackTimer?.Stop();
        ThreatFeedbackText = message;
        if (message.Length == 0) return;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (!ReferenceEquals(_feedbackTimer, timer)) return;
            _feedbackTimer = null;
            ThreatFeedbackText = "";
        };
        _feedbackTimer = timer;
        timer.Start();
    }

    // Ending the shift (only possible once every order has a decision) shows the results.
    // The "Shift complete" moment comes later, when the player logs out.
    private void EndShift()
    {
        if (_logistics.CanEndShift && (_objectives?.HasReport ?? true)) _logistics.EndShift();
    }

    // The next shift starts, so the background music comes back
    private void ContinueToNextShift()
    {
        _shiftScreen.RestoreMusic();
        _logistics.ContinueToNextShift();
    }

    private void OpenCheck(OrderRowViewModel row)
    {
        var comparison = _logistics.CompareOrder(row.Order.Id);
        if (comparison is null) return;
        Check = new OrderCheckViewModel(row, comparison, () => Check = null);
        _tutorial.Report(TutorialEvent.OrderCheckOpened);
    }

    private void NotifyScreen()
    {
        foreach (var name in new[]
        {
            nameof(IsChecking), nameof(IsListVisible), nameof(IsCheckVisible), nameof(TutorialSteps)
        })
            OnPropertyChanged(name);
    }

    private void Reload()
    {
        // The check screen only exists while the player is working
        if (_logistics.Phase != RunPhase.Working) _check = null;

        OrderStatus? status = _filter switch
        {
            Pending => OrderStatus.PendingReview,
            Accepted => OrderStatus.Accepted,
            Denied => OrderStatus.Denied,
            _ => null
        };

        int shift = _logistics.CurrentShift;
        var orders = _logistics.GetOrders(status);
        var rows = new List<OrderRowViewModel>();
        foreach (var order in orders)
        {
            if (_rowsById.TryGetValue(order.Id, out var row)) row.Update(order, shift);
            else _rowsById[order.Id] = row = new OrderRowViewModel(order, shift, Decide, Flag, OpenCheck, rows.Count == 0);
            rows.Add(row);
        }

        Rows.Clear();
        foreach (var row in rows.OrderBy(row => row.IsCorrectlyHandled)) Rows.Add(row);

        _endShiftCommand.RaiseCanExecuteChanged();
        foreach (var name in new[]
        {
            nameof(ShiftLabel), nameof(PendingText), nameof(IsWorking), nameof(IsReviewing), nameof(IsComplete), nameof(IsEmpty),
            nameof(IsAllSelected), nameof(IsPendingSelected), nameof(IsAcceptedSelected), nameof(IsDeniedSelected),
            nameof(Check), nameof(IsChecking), nameof(IsListVisible), nameof(IsCheckVisible),
            nameof(NewReasonsText), nameof(HasNewReasons), nameof(IsTutorialVisible), nameof(TutorialSteps),
            nameof(Result), nameof(ResultTitle), nameof(ResultScoreText), nameof(ResultItems), nameof(ContinueText),
            nameof(FinalScoreText), nameof(ShiftScoreLines)
        })
            OnPropertyChanged(name);
    }
}
