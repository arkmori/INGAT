using System.Windows.Input;
using Ingat.Application.DTOs;
using Ingat.Application.Services;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>One objective row: title, [done/total] and a tick once it is complete.</summary>
public sealed record ObjectiveItem(string Title, string CounterText, bool IsComplete);

/// <summary>Home: the shift's objectives, ticked off as the player completes them.</summary>
public sealed class HomePageViewModel : PageViewModelBase, IDisposable
{
    private readonly ShiftObjectivesService _objectives;

    public HomePageViewModel(ShiftObjectivesService objectives, ICommand? endShiftCommand = null,
        ICommand? logoutCommand = null) : base("Home")
    {
        _objectives = objectives;
        EndShiftCommand = endShiftCommand;
        LogoutCommand = logoutCommand;
        _objectives.Changed += OnChanged;
    }

    public string ShiftHeading => $"Shift {ShiftObjectivesService.ShiftText(_objectives.CurrentShift)}";

    public bool AreObjectivesUnlocked => _objectives.AreObjectivesUnlocked;

    public bool IsObjectivesLocked => !AreObjectivesUnlocked;

    public string ObjectivesLockedText => "Open the Daily Objective email in the Emails tab to view this shift's tasks.";

    public IReadOnlyList<ObjectiveItem> Objectives =>
        _objectives.Objectives.Select(o => new ObjectiveItem(o.Title, o.CounterText, o.IsComplete)).ToList();

    // The End shift and Logout buttons under the objective list (the same commands as the sidebar buttons)
    public ICommand? EndShiftCommand { get; }
    public ICommand? LogoutCommand { get; }

    // End shift is only shown while the shift is still being worked
    public bool IsWorking => _objectives.IsShiftInProgress;

    public override void Refresh() => OnChanged();

    public void Dispose() => _objectives.Changed -= OnChanged;

    private void OnChanged()
    {
        OnPropertyChanged(nameof(ShiftHeading));
        OnPropertyChanged(nameof(IsObjectivesLocked));
        OnPropertyChanged(nameof(AreObjectivesUnlocked));
        OnPropertyChanged(nameof(ObjectivesLockedText));
        OnPropertyChanged(nameof(Objectives));
        OnPropertyChanged(nameof(IsWorking));
    }
}
