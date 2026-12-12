using Ingat.App.ViewModels.Windows;

namespace Ingat.App.Services;

/// <summary>Opens the "Shift Report" window when a shift (or the tutorial) ends. ViewModels call this; the desktop draws the window.</summary>
public interface IShiftReportPresenter
{
    void Show(ShiftReportViewModel report);

    /// <summary>The "Tutorial complete" window, shown when the player is done with the tutorial.</summary>
    void Show(TutorialCompleteViewModel tutorial);

    /// <summary>Closes the report and tutorial windows if they are open (for example when the player logs out).</summary>
    void Close();
}

/// <summary>Does nothing. Used by tests and when nothing else is wired up.</summary>
public sealed class NullShiftReportPresenter : IShiftReportPresenter
{
    public void Show(ShiftReportViewModel report) { }
    public void Show(TutorialCompleteViewModel tutorial) { }
    public void Close() { }
}
