using Ingat.App.ViewModels.Windows;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Windows;

public class TutorialCompleteViewModelTests
{
    private static TutorialCompleteViewModel Create(Action? back = null, Action? start = null, int shifts = 5) =>
        new(shifts, back ?? (() => { }), start ?? (() => { }));

    [Fact]
    public void ItListsTheFourInstalledSkills()
    {
        var vm = Create();

        Assert.Equal(4, vm.Skills.Count);
        Assert.Equal("4 OF 4", vm.SkillsCountText);
        Assert.Equal("Inspect messages", vm.Skills[0].Title);
    }

    [Fact]
    public void TheFooterShowsTheFirstShiftOutOfTheWeek()
    {
        Assert.Equal("Shift 01 of 05", Create(shifts: 5).ShiftText);
        Assert.Equal("Shift 01 of 04", Create(shifts: 4).ShiftText);
    }

    [Fact]
    public void Back_ClosesTheWindow_ThenGoesBack()
    {
        var calls = new List<string>();
        var vm = Create(back: () => calls.Add("back"), start: () => calls.Add("start"));
        vm.Close = () => calls.Add("close");

        vm.BackCommand.Execute(null);

        Assert.Equal(new[] { "close", "back" }, calls);
    }

    [Fact]
    public void StartFirstShift_ClosesTheWindow_ThenStarts()
    {
        var calls = new List<string>();
        var vm = Create(back: () => calls.Add("back"), start: () => calls.Add("start"));
        vm.Close = () => calls.Add("close");

        vm.StartCommand.Execute(null);

        Assert.Equal(new[] { "close", "start" }, calls);
    }
}
