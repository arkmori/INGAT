using Ingat.App.ViewModels.Tutorial;
using Xunit;
using static Ingat.App.ViewModels.Tutorial.TutorialEvent;

namespace Ingat.App.Tests.ViewModels.Tutorial;

public sealed class TutorialViewModelTests
{
    private static TutorialViewModel AtBrowser()
    {
        var vm = new TutorialViewModel();
        vm.Begin();
        vm.NextCommand.Execute(null); // desktop intro
        vm.NextCommand.Execute(null); // open browser instruction
        return vm;
    }

    private static TutorialViewModel AtEmailWalkthrough()
    {
        var vm = AtBrowser();
        vm.Report(UpdatePromptShown);
        vm.Report(UpdatePromptDismissed);
        vm.NextCommand.Execute(null); // update safety
        vm.NextCommand.Execute(null); // create account
        vm.Report(CreateAccountScreenShown);
        vm.Report(AccountCreated);
        vm.Report(PhishingDomainRestored);
        vm.NextCommand.Execute(null); // phishing explanation
        vm.Report(LoggedIn);
        return vm;
    }

    [Fact]
    public void OpeningTutorialAdvancesByClickWithoutShowingNextButtons()
    {
        var vm = new TutorialViewModel();
        vm.Begin();

        Assert.Equal(TutorialStep.Intro, vm.Step);
        Assert.True(vm.TapToContinue);
        Assert.False(vm.ShowNext);

        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.DesktopReply, vm.Step);
        Assert.True(vm.TapToContinue);
        Assert.False(vm.ShowNext);

        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.OpenBrowser, vm.Step);
    }

    [Fact]
    public void BrowserUpdateChallengeMustBeHandledBeforeAccountSetup()
    {
        var vm = AtBrowser();
        vm.Report(UpdatePromptShown);
        Assert.Equal(TutorialStep.UpdateChallenge, vm.Step);
        Assert.False(vm.ShowDialogue);

        vm.Report(UpdatePromptDismissed);
        Assert.Equal(TutorialStep.UpdateClosedOk, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.UpdateSafety, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.OpenCreateAccount, vm.Step);
    }

    [Fact]
    public void AccountCreationAndPhishingCheckLeadToLoginAndEmailWalkthrough()
    {
        var vm = AtBrowser();
        vm.Report(UpdatePromptShown);
        vm.Report(UpdatePromptDismissed);
        vm.NextCommand.Execute(null);
        vm.NextCommand.Execute(null);
        vm.Report(CreateAccountScreenShown);
        vm.Report(WeakPasswordRejected);
        Assert.Contains("secure password", vm.Text);

        vm.Report(AccountCreated);
        Assert.Equal(TutorialStep.PhishingDomainInstruction, vm.Step);
        vm.Report(PhishingDomainRestored);
        Assert.Equal(TutorialStep.ExplainPhishing, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.LogIn, vm.Step);
        vm.Report(LoggedIn);
        Assert.Equal(TutorialStep.OpenEmails, vm.Step);
    }

    [Fact]
    public void TutorialWaitsForTheShiftToEndAndLogoutBeforeCompletion()
    {
        var vm = AtEmailWalkthrough();
        vm.Report(EmailTabOpened);
        vm.Report(ObjectiveMailOpened);
        vm.Report(ObjectivesCopied);
        vm.Report(TicketsOpened);
        vm.Report(TicketOpened);
        vm.Report(TicketAnswered);
        vm.Report(OrdersOpened);
        vm.Report(OrderCheckOpened);
        vm.Report(OrderDecisionMade);
        vm.Report(InventoryOpened);
        vm.NextCommand.Execute(null);
        vm.Report(ReportsOpened);
        vm.Report(DailyReportGenerated);

        Assert.Equal(TutorialStep.EndShiftInstruction, vm.Step);
        vm.Report(TutorialShiftEnded);
        Assert.Equal(TutorialStep.AfterShiftQuestion, vm.Step);
        Assert.True(vm.IsActive);

        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.AfterShiftReply, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.AfterShiftPraise, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.True(vm.IsFinished);
    }

    [Fact]
    public void CannotSkipTheObjectiveWalkthroughToFinish()
    {
        var vm = new TutorialViewModel();
        vm.Begin();
        vm.Report(TutorialShiftEnded);

        Assert.NotEqual(TutorialStep.Done, vm.Step);
        Assert.True(vm.IsActive);
    }
}
