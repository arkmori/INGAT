using Ingat.App.ViewModels.Tutorial;
using Xunit;
using static Ingat.App.ViewModels.Tutorial.TutorialEvent;

namespace Ingat.App.Tests.ViewModels.Tutorial;

public sealed class TutorialViewModelTests
{
    private static TutorialViewModel Started()
    {
        var vm = new TutorialViewModel();
        vm.Begin();
        vm.NextCommand.Execute(null);
        vm.NextCommand.Execute(null);
        vm.NextCommand.Execute(null);
        return vm;
    }

    private static TutorialViewModel AtLoginPhishingPrompt()
    {
        var vm = Started();
        vm.Report(BrowserOpened);
        vm.Report(UpdatePromptDismissed);
        vm.NextCommand.Execute(null);
        vm.NextCommand.Execute(null);
        vm.Report(CreateAccountScreenShown);
        vm.Report(AccountCreated);
        vm.Report(LoggedIn);
        vm.Report(LoginPhishingDomainShown);
        return vm;
    }

    [Fact]
    public void StartsByAskingThePlayerToOpenTheBrowser()
    {
        var vm = Started();
        Assert.Equal(TutorialStep.TurnOnComputer, vm.Step);
        Assert.Equal(new[] { TutorialIds.DesktopIngatIcon }, vm.Targets);
        vm.Report(LoggedIn);
        Assert.Equal(TutorialStep.TurnOnComputer, vm.Step);
    }

    [Fact]
    public void BrowserUpdateChallengeMustBeHandledBeforeAccountSetup()
    {
        var vm = Started();
        vm.Report(BrowserOpened);
        Assert.Equal(TutorialStep.UpdateChallenge, vm.Step);
        Assert.False(vm.ShowDialogue);
        vm.Report(UpdatePromptDismissed);
        Assert.Equal(TutorialStep.UpdateClosedOk, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.UpdateWarning, vm.Step);
        vm.NextCommand.Execute(null);
        Assert.Equal(TutorialStep.OpenCreateAccount, vm.Step);
    }

    [Fact]
    public void WeakPasswordKeepsAccountSetupOnScreen()
    {
        var vm = Started();
        vm.Report(BrowserOpened);
        vm.Report(UpdatePromptDismissed);
        vm.NextCommand.Execute(null);
        vm.NextCommand.Execute(null);
        vm.Report(CreateAccountScreenShown);
        vm.Report(WeakPasswordRejected);
        Assert.Equal(TutorialViewModel.WeakPasswordLine, vm.Text);
        vm.Report(AccountCreated);
        Assert.Equal(TutorialStep.LogIn, vm.Step);
    }

    [Fact]
    public void PhishingAddressMustBeCorrectedBeforeTheEmailWalkthrough()
    {
        var vm = AtLoginPhishingPrompt();
        Assert.Equal(TutorialStep.LoginPhishingPrompt, vm.Step);
        Assert.Equal(new[] { TutorialIds.LoginAddressBar }, vm.Targets);
        vm.Report(LoginPhishingCompleted);
        Assert.Equal(TutorialStep.OpenEmails, vm.Step);
    }

    [Fact]
    public void CompletionWaitsForEveryStepAndForTheLogoutObjective()
    {
        var vm = AtLoginPhishingPrompt();
        vm.Report(LoginPhishingCompleted);
        vm.Report(EmailsOpened);
        vm.Report(ObjectivesMailOpened);
        vm.Report(ObjectivesCopied);
        vm.Report(TicketsOpened);
        vm.Report(TicketOpened);
        vm.Report(TicketAnswered);
        vm.Report(OrdersOpened);
        vm.Report(InventoryOpened);
        vm.Report(ReportsOpened);

        Assert.Equal(TutorialStep.AwaitObjectives, vm.Step);
        Assert.False(vm.IsActive);
        vm.Report(AllObjectivesComplete);
        Assert.Equal(TutorialStep.PostLogoutQuestion, vm.Step);
        Assert.True(vm.ShowChoices);
        vm.Choices[0].Command.Execute(null);
        Assert.Equal(TutorialStep.TutorialComplete, vm.Step);
        Assert.True(vm.IsActive);
        vm.NextCommand.Execute(null);
        Assert.True(vm.IsFinished);
    }

    [Fact]
    public void CannotSkipObjectiveWalkthroughToShowTheCompletionScreen()
    {
        var vm = Started();
        vm.Report(AllObjectivesComplete);
        Assert.NotEqual(TutorialStep.TutorialComplete, vm.Step);
        Assert.NotEqual(TutorialStep.PostLogoutQuestion, vm.Step);
    }
}
