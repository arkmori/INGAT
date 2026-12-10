using Ingat.App.ViewModels.Game.Pages;
using Ingat.Application.Services;
using Ingat.Domain.Enums;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Game;

public class OrdersPageViewModelTests
{
    private static OrdersPageViewModel Create() => new(new LogisticsRunService(new InMemoryLogisticsSeed()));

    private static OrderRowViewModel FirstPending(OrdersPageViewModel page) =>
        page.Rows.First(r => r.Order.CanDecide);

    private static void AcceptAll(OrdersPageViewModel page)
    {
        foreach (var row in page.Rows.Where(r => r.Order.CanDecide).ToList())
            row.AcceptCommand.Execute(null);
    }

    [Fact]
    public void Shift1_ShowsTheWalkthrough_WithStepOneCurrent()
    {
        var page = Create();

        Assert.True(page.IsTutorialVisible);
        Assert.True(page.TutorialSteps[0].IsCurrent);
        Assert.Contains("PO-2041", page.TutorialSteps[0].Text);
    }

    [Fact]
    public void CheckingAnOrder_OpensTheComparison_AndMovesTheWalkthroughToStepTwo()
    {
        var page = Create();

        FirstPending(page).CheckCommand.Execute(null);

        Assert.True(page.IsChecking);
        Assert.True(page.IsCheckVisible);
        Assert.False(page.IsListVisible);
        Assert.Equal("Check PO-2041", page.Check!.Title);
        Assert.True(page.TutorialSteps[1].IsCurrent);
    }

    [Fact]
    public void BackToOrders_ClosesTheComparison()
    {
        var page = Create();
        FirstPending(page).CheckCommand.Execute(null);

        page.Check!.BackCommand.Execute(null);

        Assert.False(page.IsChecking);
        Assert.True(page.IsListVisible);
    }

    [Fact]
    public void DecidingInTheCheckScreen_ReturnsToTheList_AndMovesTheWalkthroughToStepThree()
    {
        var page = Create();
        FirstPending(page).CheckCommand.Execute(null);

        page.Check!.Row.AcceptCommand.Execute(null);

        Assert.False(page.IsChecking);
        Assert.True(page.IsListVisible);
        Assert.True(page.TutorialSteps[2].IsCurrent);
    }

    [Fact]
    public void FlagButtons_AreHiddenUntilTheReasonIsUnlocked()
    {
        var page = Create();
        var row = FirstPending(page);

        Assert.True(row.FlagOptions.First(o => o.Reason == FlagReason.OrderNotFound).IsAvailable);
        Assert.True(row.FlagOptions.First(o => o.Reason == FlagReason.QuantityMismatch).IsAvailable);
        Assert.False(row.FlagOptions.First(o => o.Reason == FlagReason.DuplicateOrder).IsAvailable);
        Assert.False(row.FlagOptions.First(o => o.Reason == FlagReason.UnsafeAttachment).IsAvailable);
    }

    [Fact]
    public void TheNewReasonsLine_NamesWhatUnlocksThisShift()
    {
        var page = Create();

        Assert.True(page.HasNewReasons);
        Assert.Contains("Quantity mismatch", page.NewReasonsText);
        Assert.DoesNotContain("Duplicate order", page.NewReasonsText);
    }

    [Fact]
    public void TheWalkthrough_DisappearsAfterShiftOne_AndNewReasonsUnlock()
    {
        var page = Create();
        AcceptAll(page);
        page.EndShiftCommand.Execute(null);
        page.ContinueCommand.Execute(null);

        Assert.False(page.IsTutorialVisible);
        Assert.Contains("Duplicate order", page.NewReasonsText);
        Assert.True(FirstPending(page).FlagOptions.First(o => o.Reason == FlagReason.DuplicateOrder).IsAvailable);
    }

    [Fact]
    public void TheCheckScreen_ClosesWhenTheShiftEnds()
    {
        var page = Create();
        FirstPending(page).CheckCommand.Execute(null);
        page.Check!.BackCommand.Execute(null);
        AcceptAll(page);

        page.EndShiftCommand.Execute(null);

        Assert.False(page.IsChecking);
        Assert.True(page.IsReviewing);
    }
}