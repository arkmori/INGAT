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
    private DispatcherTimer? _wrongPulseTimer;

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
        IsWrongPulseSet(false);
        Dispatcher.UIThread.Post(() =>
        {
            IsWrongPulseSet(true);
            _wrongPulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
            _wrongPulseTimer.Tick += (_, _) =>
            {
                _wrongPulseTimer?.Stop();
                IsWrongPulseSet(false);
            };
            _wrongPulseTimer.Start();
        }, DispatcherPriority.Background);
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
/// System Tickets. In the tutorial shift the page first shows a fake "update" prompt (the fake download challenge):
/// closing it is the safe choice, following it to the download site and pressing any button is not.
/// </summary>
public sealed class TicketsPageViewModel : PageViewModelBase, IDisposable
{
    public const string FakeDownloadSource = "Fake download";

    private enum UpdateStage { None, Prompt, DownloadSite }

    private readonly LogisticsRunService _logistics;
    private readonly TicketService _tickets;
    private readonly ThreatLog _threats;
    private readonly ISoundEffects _sfx;
    private UpdateStage _stage;
    private string _managerMessage = "";

    public TicketsPageViewModel(LogisticsRunService logistics, TicketService tickets, ThreatLog threats,
        ISoundEffects? sfx = null) : base("Tickets")
    {
        _logistics = logistics;
        _tickets = tickets;
        _threats = threats;
        _sfx = sfx ?? new NullSoundEffects();

        Items = new ObservableCollection<TicketItemViewModel>();
        CloseUpdatePromptCommand = new RelayCommand(CloseUpdatePrompt);
        OpenDownloadSiteCommand = new RelayCommand(() => Stage = UpdateStage.DownloadSite);
        DownloadButtons = new[] { "Download", "Download now", "Fast download", "Free download" }
            .Select(text => new ChoiceViewModel(text, new RelayCommand(Download))).ToList();

        _logistics.Changed += OnRunChanged;
        Reload();
    }

    public ObservableCollection<TicketItemViewModel> Items { get; }
    public IReadOnlyList<ChoiceViewModel> DownloadButtons { get; }

    public ICommand CloseUpdatePromptCommand { get; }
    public ICommand OpenDownloadSiteCommand { get; }

    private UpdateStage Stage
    {
        get => _stage;
        set
        {
            if (!SetProperty(ref _stage, value)) return;
            OnPropertyChanged(nameof(IsUpdatePromptVisible));
            OnPropertyChanged(nameof(IsDownloadSiteVisible));
            OnPropertyChanged(nameof(AreTicketsVisible));
        }
    }

    public bool IsUpdatePromptVisible => Stage == UpdateStage.Prompt;
    public bool IsDownloadSiteVisible => Stage == UpdateStage.DownloadSite;
    public bool AreTicketsVisible => Stage == UpdateStage.None;

    public string ManagerMessage
    {
        get => _managerMessage;
        private set
        {
            if (SetProperty(ref _managerMessage, value)) OnPropertyChanged(nameof(HasManagerMessage));
        }
    }

    public bool HasManagerMessage => ManagerMessage.Length > 0;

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

        // Only the tutorial has the update prompt, and only until the player has answered it
        Stage = shift == 1 && !_threats.Has(shift, FakeDownloadSource) ? UpdateStage.Prompt : UpdateStage.None;
        if (Stage == UpdateStage.Prompt) ManagerMessage = "";
        OnPropertyChanged(nameof(SummaryText));
    }

    private void CloseUpdatePrompt()
    {
        _threats.Record(_logistics.CurrentShift, FakeDownloadSource, accepted: false);
        _sfx.PlayCorrect();
        ManagerMessage = "Mane-san: It's good you didn't download any updates. Our system is on the latest version.";
        Stage = UpdateStage.None;
    }

    private void Download()
    {
        _threats.Record(_logistics.CurrentShift, FakeDownloadSource, accepted: true);
        _sfx.PlayIncorrect();
        ManagerMessage = "Mane-san: Cancel that. There's no need to update.";
        Stage = UpdateStage.None;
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
