using Ingat.App.ViewModels.Windows;
using Ingat.Application.DTOs;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Windows;

public class ShiftReportViewModelTests
{
    private static ShiftReportDto Report(bool tutorial = true, bool final = false, int through = 0, int stars = 3,
        string by = "kel", IReadOnlyList<CorrectiveTipDto>? tips = null) =>
        new(tutorial ? 1 : 3, tutorial ? "0 (Tutorial)" : "2", tutorial, final, by, 2, through, 15, 17, stars,
            new[] { new ReportObjectiveDto("Check orders", "[4/4]") },
            tips ?? new[] { new CorrectiveTipDto("Suspicious mail", "Verify the sender.") });

    private static ShiftReportViewModel Create(ShiftReportDto report, Action? view = null, Action? next = null) =>
        new(report, view ?? (() => { }), next ?? (() => { }));

    [Fact]
    public void TheTutorialReport_UsesTheTutorialWording()
    {
        var vm = Create(Report());

        Assert.Equal("SHIFT 0 \u2014 TUTORIAL RATING", vm.RatingHeader);
        Assert.Equal("VIEW TUTORIAL RESULT", vm.ViewResultText);
        Assert.Equal("NEXT SHIFT \u2192", vm.NextText);
    }

    [Fact]
    public void ALaterShift_UsesItsOwnNumber()
    {
        var vm = Create(Report(tutorial: false));

        Assert.Equal("SHIFT 2 RATING", vm.RatingHeader);
        Assert.Equal("VIEW SHIFT RESULT", vm.ViewResultText);
    }

    [Fact]
    public void TheLastShift_OffersTheFinalScore()
    {
        Assert.Equal("SEE FINAL SCORE \u2192", Create(Report(tutorial: false, final: true)).NextText);
    }

    [Fact]
    public void WhenNothingGotThrough_TheBannerIsAllClear_AndTheNameIsCapitalised()
    {
        var vm = Create(Report());

        Assert.Equal("SECURITY STATUS: ALL CLEAR", vm.BannerStatus);
        Assert.Equal("You kept the community safe today, Kel.", vm.Greeting);
        Assert.Equal("Fast thinking. Safe decisions. Zero threats got through.", vm.RatingText);
    }

    [Fact]
    public void WhenThreatsGotThrough_TheBannerWarns()
    {
        var vm = Create(Report(through: 2, stars: 2));

        Assert.Equal("SECURITY STATUS: THREATS GOT THROUGH", vm.BannerStatus);
        Assert.Contains("2 threats got through", vm.RatingText);
        Assert.Equal("GOOD JOB!", vm.RatingTitle);
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(2, 2)]
    [InlineData(1, 1)]
    public void TheStars_MatchTheRating(int stars, int earned)
    {
        var vm = Create(Report(stars: stars));

        Assert.Equal(3, vm.Stars.Count);
        Assert.Equal(earned, vm.Stars.Count(s => s.IsEarned));
    }

    [Fact]
    public void WithoutTips_TheFeedbackBoxIsHidden()
    {
        Assert.False(Create(Report(tips: Array.Empty<CorrectiveTipDto>())).HasTips);
        Assert.True(Create(Report()).HasTips);
    }

    [Fact]
    public void ViewResult_ClosesTheWindow_ThenGoesToTheResults()
    {
        var calls = new List<string>();
        var vm = Create(Report(), view: () => calls.Add("view"), next: () => calls.Add("next"));
        vm.Close = () => calls.Add("close");

        vm.ViewResultCommand.Execute(null);

        Assert.Equal(new[] { "close", "view" }, calls);
    }

    [Fact]
    public void NextShift_ClosesTheWindow_ThenStartsTheNextShift()
    {
        var calls = new List<string>();
        var vm = Create(Report(), view: () => calls.Add("view"), next: () => calls.Add("next"));
        vm.Close = () => calls.Add("close");

        vm.NextShiftCommand.Execute(null);

        Assert.Equal(new[] { "close", "next" }, calls);
    }
}
