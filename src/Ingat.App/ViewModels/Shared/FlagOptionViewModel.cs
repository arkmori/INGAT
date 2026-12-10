using System.Collections.ObjectModel;
using System.Windows.Input;
using Ingat.Application.DTOs;
using Ingat.Domain.Enums;
using Ingat.Domain.ValueObjects;

namespace Ingat.App.ViewModels.Shared;

/// <summary>One button in a flag list. Clicking it adds the flag or takes it back.</summary>
public sealed class FlagOptionViewModel : ViewModelBase
{
    private readonly int _unlockShift;
    private bool _isSelected;
    private bool _canToggle = true;
    private bool _isAvailable = true;

    public FlagOptionViewModel(FlagReasonInfo info, Action<FlagReason> onToggle)
    {
        Reason = info.Reason;
        Label = info.Label;
        Tooltip = $"{info.Code}: {info.Meaning}";
        _unlockShift = info.UnlockShift;
        ToggleCommand = new RelayCommand(() => onToggle(Reason));
    }

    public FlagReason Reason { get; }
    public string Label { get; }
    public string Tooltip { get; }

    public bool IsSelected { get => _isSelected; private set => SetProperty(ref _isSelected, value); }

    // False when flagging is closed, or when the flag was set in an earlier shift and is now locked
    public bool CanToggle { get => _canToggle; private set => SetProperty(ref _canToggle, value); }

    // False while the player has not met this reason yet. The button is hidden then.
    public bool IsAvailable { get => _isAvailable; private set => SetProperty(ref _isAvailable, value); }

    public ICommand ToggleCommand { get; }

    public void Update(IReadOnlyList<FlagStateDto> flags, bool canFlag, int currentShift)
    {
        var state = flags.FirstOrDefault(f => f.Reason == Reason);
        IsSelected = state is not null;
        CanToggle = canFlag && !(state?.IsLocked ?? false);

        // A reason that is already used stays visible
        IsAvailable = _unlockShift <= currentShift || state is not null;
    }

    /// <summary>Builds the buttons for one kind of record once.</summary>
    public static ObservableCollection<FlagOptionViewModel> Create(RecordKind kind, Action<FlagReason> onToggle) =>
        new(FlagCatalog.For(kind).Select(info => new FlagOptionViewModel(info, onToggle)));

    public static string Describe(IEnumerable<FlagStateDto> flags) =>
        string.Join(", ", flags.Select(f => FlagCatalog.Get(f.Reason).Label));
}