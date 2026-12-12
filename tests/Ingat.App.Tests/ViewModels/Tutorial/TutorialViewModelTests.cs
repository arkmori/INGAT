using Ingat.App.ViewModels.Tutorial;
using Xunit;
using static Ingat.App.ViewModels.Tutorial.TutorialEvent;

namespace Ingat.App.Tests.ViewModels.Tutorial;

public class TutorialViewModelTests
{
    private static TutorialViewModel Started()
    {
        var vm = new TutorialViewModel();
        vm.Begin();
        return vm;
    }

    private static TutorialViewModel AtTicketsStep(bool denial = false)
    {
        var vm = Started();
        vm.Choices[denial ? 0 : 1].Command.Execute(null);
        vm.Report(BrowserOpened);
        vm.Report(CreateAccountScreenShown);
        vm.Report(AccountCreated);
        vm.Report(LoggedIn);
        return vm;
    }

    [Fact]
    public void Starts_ShadowingEverything_UntilAReplyIsPicked()
    {
        var vm = Started();

        Assert.Equal(TutorialViewModel.WorkstationLine, vm.Text);
        Assert.Empty(vm.Targets);
        Assert.True(vm.ShowChoices);

        vm.Report(BrowserOpened); // nothing the scene asked for
        Assert.Equal(TutorialStep.Intro, vm.Step);
    }

    [Theory]
    [InlineData(true, TutorialViewModel.ReplyA)]
    [InlineData(false, TutorialViewModel.ReplyB)]
    public void EachReply_GetsItsOwnLine_AndAsksForTheComputer(bool denial, string expected)
    {
        var vm = Started();
        vm.Choices[denial ? 0 : 1].Command.Execute(null);

        Assert.Equal(expected, vm.Text);
        Assert.Equal(new[] { TutorialIds.DesktopIngatIcon }, vm.Targets);
    }

    [Fact]
    public void ASteps_OnlyEndsWithItsOwnAction()
    {
        var vm = Started();
        vm.Choices[1].Command.Execute(null);

        vm.Report(LoggedIn);
        vm.Report(TicketsOpened);
        vm.Report(CreateAccountScreenShown);
        Assert.Equal(TutorialStep.TurnOnComputer, vm.Step);

        vm.Report(BrowserOpened);
        Assert.Equal(TutorialStep.OpenCreateAccount, vm.Step);
    }

    [Fact]
    public void WeakPassword_ShowsTheStrongerPasswordLine_UntilTheAccountExists()
    {
        var vm = Started();
        vm.Choices[1].Command.Execute(null);
        vm.Report(BrowserOpened);
        vm.Report(CreateAccountScreenShown);

        vm.Report(WeakPasswordRejected);
        Assert.Equal(TutorialViewModel.WeakPasswordLine, vm.Text);

        vm.Report(AccountCreated);
        Assert.Equal(TutorialViewModel.TicketsLine, vm.Text);
    }

    [Fact]
    public void UpdatePrompt_ClosedOrLeftWithoutDownloading_GetsTheCompliment()
    {
        var vm = AtTicketsStep();
        vm.Report(UpdatePromptShown);
        Assert.False(vm.ShowDialogue); // a test: nobody guides the player

        vm.Report(UpdatePromptDismissed);
        Assert.Equal(TutorialViewModel.UpdateClosedLine, vm.Text);
        Assert.True(vm.ShowNext);

        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.OpenTicket, vm.Step);
    }

    [Fact]
    public void UpdateSiteDownload_IsCancelled_AndThePlayerMustGoBack()
    {
        var vm = AtTicketsStep();
        vm.Report(UpdatePromptShown);
        vm.Report(UpdateDownloadClicked);

        Assert.Equal(TutorialViewModel.UpdateDownloadLine, vm.Text);
        Assert.Equal(new[] { TutorialIds.UpdateSiteReturn }, vm.Targets);

        vm.Report(UpdateSiteClosed);
        Assert.Equal(TutorialStep.OpenTicket, vm.Step);
    }

    [Fact]
    public void Ticket_StaysClosedUntilClicked_ThenFinishesOnAnAnswer()
    {
        var vm = AtTicketsStep();
        vm.Report(TicketsOpened);

        Assert.True(vm.ConcealFirstTicket);
        vm.Report(TicketAnswered); // cannot answer a closed ticket
        Assert.Equal(TutorialStep.OpenTicket, vm.Step);

        vm.Report(TicketOpened);
        Assert.False(vm.ConcealFirstTicket);
        Assert.Equal(new[] { TutorialIds.FirstTicket }, vm.Targets);

        vm.Report(TicketAnswered);
        Assert.True(vm.IsFinished);
        Assert.False(vm.IsActive);
    }

    [Fact]
    public void Skip_EndsTheTutorial_AndReopensTheTicket()
    {
        var vm = AtTicketsStep();
        vm.Report(TicketsOpened);

        vm.Skip();

        Assert.False(vm.IsActive);
        Assert.False(vm.ConcealFirstTicket);
    }
}
