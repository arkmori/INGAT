using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Threading;
using Ingat.App.Services;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>One ticket on the page: the employee's question, the answers and what happened so far.</summary>
public sealed class TicketItemViewModel : ViewModelBase
{
    private TicketDto _dto;
    private bool _isWrongPulse;
    private double _shakeOffset;
    private DispatcherTimer? _wrongPulseTimer;
    private int _wrongPulseFrame;

    public TicketItemViewModel(TicketDto dto, Action<TicketItemViewModel, int> answer)
    {
        _dto = dto;
        Options = dto.Options.Select((text, index) =>
            new ChoiceViewModel(text, new RelayCommand(() => answer(this, index)))).ToList();
    }

    public string Id => _dto.Id;
    public string Employee => _dto.Employee;
    public string Subject => _dto.Subject;
    public string Message => _dto.Message;
    public IReadOnlyList<ChoiceViewModel> Options { get; }
    public bool IsWrongPulse => _isWrongPulse;
    public double ShakeOffset => _shakeOffset;

    public bool IsOpen => _dto.IsOpen;
    public bool HasFeedback => !string.IsNullOrEmpty(_dto.LastFeedback);
    public string Feedback => _dto.LastFeedback ?? "";
    public bool IsCorrect => _dto.IsCorrect;
    public bool IsWrong => HasFeedback && !_dto.IsCorrect;

    public string StatusText =>
        !_dto.IsResolved ? $"Open - {_dto.AttemptsLeft} {(_dto.AttemptsLeft == 1 ? "try" : "tries")} left"
        : _dto.IsCorrect ? $"Resolved (+{_dto.Points})"
        : "Closed (0)";

    public void PulseWrong(int optionIndex)
    {
        if (optionIndex >= 0 && optionIndex < Options.Count)
            Options[optionIndex].PulseWrong();

        _wrongPulseTimer?.Stop();
        _wrongPulseFrame = 0;
        SetShakeOffset(-3);
        IsWrongPulseSet(false);
        IsWrongPulseSet(true);
        _wrongPulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _wrongPulseTimer.Tick += OnWrongPulseTick;
        _wrongPulseTimer.Start();
    }

    private void OnWrongPulseTick(object? sender, EventArgs e)
    {
        double[] offsets = { 3, -2, 2, 0, 0, 0 };
        if (_wrongPulseFrame >= offsets.Length)
        {
            _wrongPulseTimer?.Stop();
            IsWrongPulseSet(false);
            return;
        }

        SetShakeOffset(offsets[_wrongPulseFrame++]);
    }

    private void SetShakeOffset(double value)
    {
        if (_shakeOffset == value) return;
        _shakeOffset = value;
        OnPropertyChanged(nameof(ShakeOffset));
    }

    private void IsWrongPulseSet(bool value)
    {
        if (_isWrongPulse == value) return;
        _isWrongPulse = value;
        OnPropertyChanged(nameof(IsWrongPulse));
    }

    public void Update(TicketDto dto)
    {
        _dto = dto;
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(HasFeedback));
        OnPropertyChanged(nameof(Feedback));
        OnPropertyChanged(nameof(IsCorrect));
        OnPropertyChanged(nameof(IsWrong));
        OnPropertyChanged(nameof(StatusText));
    }
}

/// <summary>
/// System Tickets. Each shift draws a set of employee questions and tracks their answers.
/// </summary>
public sealed class TicketsPageViewModel : PageViewModelBase, IDisposable
{
    private readonly LogisticsRunService _logistics;
    private readonly TicketService _tickets;
    private readonly ISoundEffects _sfx;

    public TicketsPageViewModel(LogisticsRunService logistics, TicketService tickets, ISoundEffects? sfx = null)
        : base("Tickets")
    {
        _logistics = logistics;
        _tickets = tickets;
        _sfx = sfx ?? new NullSoundEffects();

        Items = new ObservableCollection<TicketItemViewModel>();

        _logistics.Changed += OnRunChanged;
        Reload();
    }

    public ObservableCollection<TicketItemViewModel> Items { get; }

    public string SummaryText
    {
        get
        {
            int shift = _logistics.CurrentShift;
            return $"{_tickets.Resolved(shift)} of {_tickets.Total(shift)} tickets resolved.";
        }
    }

    public override void Refresh() => Reload();

    public void Dispose() => _logistics.Changed -= OnRunChanged;

    // A new shift or run: draw the tickets again
    private void OnRunChanged() => Reload();

    private void Reload()
    {
        int shift = _logistics.CurrentShift;

        Items.Clear();
        foreach (var dto in _tickets.GetTickets(shift)) Items.Add(new TicketItemViewModel(dto, Answer));

        OnPropertyChanged(nameof(SummaryText));
    }

    private void Answer(TicketItemViewModel item, int optionIndex)
    {
        int shift = _logistics.CurrentShift;
        var result = _tickets.Answer(shift, item.Id, optionIndex);
        if (result is null) return;

        if (result.IsCorrect) _sfx.PlayCorrect();
        else
        {
            _sfx.PlayIncorrect();
            item.PulseWrong(optionIndex);
        }

        var updated = _tickets.GetTickets(shift).First(t => t.Id == item.Id);
        item.Update(updated);
        OnPropertyChanged(nameof(SummaryText));
    }
}
