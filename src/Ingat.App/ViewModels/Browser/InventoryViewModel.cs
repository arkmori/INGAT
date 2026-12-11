using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.App.Services;
using Ingat.App.ViewModels.Shared;
using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Domain.Enums;

namespace Ingat.App.ViewModels.Browser;

/// <summary>The Inventory tab: the warehouse record for the current shift. Click-only, nothing here can be edited.</summary>
public sealed class InventoryViewModel : ViewModelBase, IBrowserPage, IDisposable
{
    public enum InventoryScreen { Entries, Stock }

    // One screen of this page: the list or the stock summary, and which entry is open (if any)
    private sealed record ScreenState(InventoryScreen Screen, string? EntryId);

    private readonly LogisticsRunService _logistics;
    private readonly Stack<ScreenState> _back = new();
    private readonly ObservableCollection<FlagOptionViewModel> _flagOptions;
    private InventoryScreen _screen = InventoryScreen.Entries;
    private InventoryEntryDto? _openEntry;
    private string _direction = LogisticsRunService.AllDirections;
    private string _status = LogisticsRunService.AllStatuses;
    private string _warehouse = LogisticsRunService.AllWarehouses;
    private string _counterparty = LogisticsRunService.AllCounterparties;
    private bool _flaggedOnly;
    private readonly ISoundEffects _sfx;
    private bool _isContactRevealed;
    private ContactDto _contact = new("—", "—", "—", true);
    private bool _syncing;

    public InventoryViewModel(LogisticsRunService logistics, ISoundEffects? sfx = null)
    {
        _logistics = logistics;
        _sfx = sfx ?? new NullSoundEffects();

        Entries = new ObservableCollection<InventoryEntryDto>();
        StockLines = new ObservableCollection<StockLineDto>();
        Directions = new ObservableCollection<string>();
        Statuses = new ObservableCollection<string>();
        Warehouses = new ObservableCollection<string>();
        Counterparties = new ObservableCollection<string>();
        _flagOptions = FlagOptionViewModel.Create(RecordKind.InventoryEntry, ToggleFlag);

        ShowEntriesCommand = new RelayCommand(() => NavigateTo(InventoryScreen.Entries, null));
        ShowStockCommand = new RelayCommand(() => NavigateTo(InventoryScreen.Stock, null));
        OpenEntryCommand = new RelayCommand(parameter =>
        {
            if (parameter is InventoryEntryDto entry) NavigateTo(_screen, entry.Id);
        });
        CloseEntryCommand = new RelayCommand(() => NavigateTo(_screen, null));
        ToggleContactCommand = new RelayCommand(() =>
        {
            _isContactRevealed = !_isContactRevealed;
            LoadContact();
        });

        _logistics.Changed += OnLogisticsChanged;
        Reload();
    }

    public event Action<PageNavigationKind>? Navigated;

    public string Heading => "Goodman Logistic - Inventory";
    public string ShiftLabel => _logistics.ShiftLabel;

    public ObservableCollection<InventoryEntryDto> Entries { get; }
    public ObservableCollection<StockLineDto> StockLines { get; }
    public ObservableCollection<string> Directions { get; }
    public ObservableCollection<string> Statuses { get; }
    public ObservableCollection<string> Warehouses { get; }
    public ObservableCollection<string> Counterparties { get; }

    // Filters. ComboBoxes clear their selection while their items change, so null is ignored.
    public string Direction { get => _direction; set => SetFilter(ref _direction, value); }
    public string Status { get => _status; set => SetFilter(ref _status, value); }
    public string Warehouse { get => _warehouse; set => SetFilter(ref _warehouse, value); }
    public string Counterparty { get => _counterparty; set => SetFilter(ref _counterparty, value); }

    public bool FlaggedOnly
    {
        get => _flaggedOnly;
        set { if (SetProperty(ref _flaggedOnly, value) && !_syncing) Reload(); }
    }

    public InventoryEntryDto? OpenEntry => _openEntry;

    public ObservableCollection<FlagOptionViewModel> FlagOptions => _flagOptions;

    public ContactDto Contact { get => _contact; private set => SetProperty(ref _contact, value); }
    public string ContactButtonText => _isContactRevealed ? "Hide contact details" : "Show contact details";

    public bool IsListVisible => _screen == InventoryScreen.Entries && _openEntry is null;
    public bool IsStockVisible => _screen == InventoryScreen.Stock && _openEntry is null;
    public bool IsDetailVisible => _openEntry is not null;
    public bool IsEntriesTab => _screen == InventoryScreen.Entries;
    public bool IsStockTab => _screen == InventoryScreen.Stock;
    public bool IsEmpty => Entries.Count == 0;
    public bool CanFlag => _logistics.Phase == RunPhase.Working;

    public ICommand ShowEntriesCommand { get; }
    public ICommand ShowStockCommand { get; }
    public ICommand OpenEntryCommand { get; }
    public ICommand CloseEntryCommand { get; }
    public ICommand ToggleContactCommand { get; }

    // Returns to the previous screen of this page (called by the browser's Back button)
    public void GoBack()
    {
        if (_back.Count == 0) return;

        var state = _back.Pop();
        Show(state.Screen, state.EntryId);
    }

    // Puts the filters back to "All" and hides the contact details. Flags the player set are kept.
    public void Refresh()
    {
        _syncing = true;
        _direction = LogisticsRunService.AllDirections;
        _status = LogisticsRunService.AllStatuses;
        _warehouse = LogisticsRunService.AllWarehouses;
        _counterparty = LogisticsRunService.AllCounterparties;
        _flaggedOnly = false;
        _isContactRevealed = false;
        _syncing = false;

        OnPropertyChanged(nameof(Direction));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(Warehouse));
        OnPropertyChanged(nameof(Counterparty));
        OnPropertyChanged(nameof(FlaggedOnly));
        Reload();
    }

    public void Dispose() => _logistics.Changed -= OnLogisticsChanged;

    private void OnLogisticsChanged() => Reload();

    private void SetFilter(ref string field, string? value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (value is null) return;
        if (SetProperty(ref field, value, name) && !_syncing) Reload();
    }

    private void ToggleFlag(FlagReason reason)
    {
        if (_openEntry is null) return;
        if (_logistics.ToggleFlag(RecordKind.InventoryEntry, _openEntry.Id, reason)) _sfx.PlayPutDown();
    }

    // Moves to a new screen and remembers the old one for the browser's Back button
    private void NavigateTo(InventoryScreen screen, string? entryId)
    {
        if (screen == _screen && entryId == _openEntry?.Id) return;

        _back.Push(new ScreenState(_screen, _openEntry?.Id));
        Show(screen, entryId);
        Navigated?.Invoke(PageNavigationKind.Forward);
    }

    private void Show(InventoryScreen screen, string? entryId)
    {
        _screen = screen;
        _isContactRevealed = false;
        _openEntry = entryId is null ? null : _logistics.FindEntry(entryId);
        OnPropertyChanged(nameof(OpenEntry));
        LoadContact();
        UpdateFlagOptions();
        NotifyViewState();
    }

    // Rebuilds everything from the run service. Called on start and after every change of shift, decision or flag.
    private void Reload()
    {
        _syncing = true;
        var options = _logistics.GetFilterOptions();
        SyncOptions(Directions, options.Directions);
        SyncOptions(Statuses, options.Statuses);
        SyncOptions(Warehouses, options.Warehouses);
        SyncOptions(Counterparties, options.Counterparties);

        // A selection that no longer exists (for example a status nobody has any more) goes back to "All"
        if (!Statuses.Contains(_status)) { _status = Statuses[0]; OnPropertyChanged(nameof(Status)); }
        if (!Counterparties.Contains(_counterparty)) { _counterparty = Counterparties[0]; OnPropertyChanged(nameof(Counterparty)); }
        _syncing = false;

        var filter = new InventoryFilter(_direction, _status, _warehouse, _counterparty, _flaggedOnly);
        ReplaceAll(Entries, _logistics.GetEntries(filter));
        ReplaceAll(StockLines, _logistics.GetStockSummary());

        if (_openEntry is not null) _openEntry = _logistics.FindEntry(_openEntry.Id);
        OnPropertyChanged(nameof(OpenEntry));
        OnPropertyChanged(nameof(ShiftLabel));
        OnPropertyChanged(nameof(CanFlag));
        LoadContact();
        UpdateFlagOptions();
        NotifyViewState();
    }

    private void LoadContact()
    {
        Contact = _openEntry is null
            ? new ContactDto("—", "—", "—", true)
            : _logistics.GetContact(_openEntry.PartnerName, _isContactRevealed);
        OnPropertyChanged(nameof(ContactButtonText));
    }

    private void UpdateFlagOptions()
    {
        var flags = _openEntry?.Flags ?? Array.Empty<FlagStateDto>();
        foreach (var option in _flagOptions)
            option.Update(flags, CanFlag && _openEntry is not null, _logistics.CurrentShift);
    }

    private void NotifyViewState()
    {
        OnPropertyChanged(nameof(IsListVisible));
        OnPropertyChanged(nameof(IsStockVisible));
        OnPropertyChanged(nameof(IsDetailVisible));
        OnPropertyChanged(nameof(IsEntriesTab));
        OnPropertyChanged(nameof(IsStockTab));
        OnPropertyChanged(nameof(IsEmpty));
    }

    private static void ReplaceAll<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items) target.Add(item);
    }

    // Updates a list in place so the ComboBox keeps its selection when the options barely change
    private static void SyncOptions(ObservableCollection<string> target, IReadOnlyList<string> wanted)
    {
        for (int i = target.Count - 1; i >= 0; i--)
            if (!wanted.Contains(target[i])) target.RemoveAt(i);

        for (int i = 0; i < wanted.Count; i++)
        {
            int index = target.IndexOf(wanted[i]);
            if (index < 0) target.Insert(i, wanted[i]);
            else if (index != i) target.Move(index, i);
        }
    }
}