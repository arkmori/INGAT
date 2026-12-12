using System.Windows.Input;

namespace Ingat.App.ViewModels.Windows;

public sealed record SkillItem(string Title, string Description);

/// <summary>
/// The "Tutorial complete" setup wizard. BACK goes back to the Shift Report, START FIRST SHIFT begins the first real shift.
/// </summary>
public sealed class TutorialCompleteViewModel : ViewModelBase
{
    private readonly int _totalShifts;

    public TutorialCompleteViewModel(int totalShifts, Action back, Action startFirstShift)
    {
        _totalShifts = totalShifts;

        BackCommand = new RelayCommand(() =>
        {
            Close?.Invoke();
            back();
        });
        StartCommand = new RelayCommand(() =>
        {
            Close?.Invoke();
            startFirstShift();
        });
    }

    /// <summary>Set by whoever opened the window; closes it.</summary>
    public Action? Close { get; set; }

    public ICommand BackCommand { get; }
    public ICommand StartCommand { get; }

    public IReadOnlyList<SkillItem> Skills { get; } = new[]
    {
        new SkillItem("Inspect messages", "Check the sender, link, tone, and attachments."),
        new SkillItem("Sort your inbox", "Report suspicious messages and keep safe ones."),
        new SkillItem("Protect accounts", "Create strong, unique passwords you can recall."),
        new SkillItem("Review privacy", "Share less and keep personal details protected."),
    };

    public string SkillsCountText => $"{Skills.Count} OF {Skills.Count}";

    public string ShiftText => $"Shift 01 of {_totalShifts:00}";
}
