using Ingat.App.Services;
using Ingat.App.ViewModels.Dialogue;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Dialogue;

public class DialogueViewModelTests
{
    private static (DialogueViewModel Vm, PlayerSession Session) Create()
    {
        var session = new PlayerSession();
        return (new DialogueViewModel(session), session);
    }

    // Moves to the line where the name is asked (Janitor!, Yes…?, What's your name?, then the prompt)
    private static void GoToNamePrompt(DialogueViewModel vm)
    {
        vm.Advance();
        vm.Advance();
        vm.Advance();
    }

    [Fact]
    public void Starts_OnTheJanitorLine()
    {
        var (vm, _) = Create();

        Assert.Equal("Mane-san", vm.Speaker);
        Assert.Equal("Hey, you! Janitor!", vm.Text);
        Assert.False(vm.IsNameInput);
    }

    [Fact]
    public void AsksForTheName_AndWaitsForIt()
    {
        var (vm, _) = Create();

        GoToNamePrompt(vm);
        vm.Advance(); // must not move on until a name is confirmed

        Assert.True(vm.IsNameInput);
    }

    [Fact]
    public void TypedName_IsStoredAndUsedInTheNextLine()
    {
        var (vm, session) = Create();
        GoToNamePrompt(vm);

        vm.NameInput = "  Kel ";
        vm.ConfirmName();

        Assert.Equal("Kel", session.Name);
        Assert.False(vm.IsNameInput);
        Assert.Contains("Kel", vm.Text);
    }

    [Fact]
    public void BlankName_BecomesPlayer007()
    {
        var (vm, session) = Create();
        GoToNamePrompt(vm);

        vm.NameInput = "   ";
        vm.ConfirmName();

        Assert.Equal("Player 007", session.Name);
    }

    [Fact]
    public void Skip_BeforeTheNameIsChosen_UsesPlayer007_AndFinishes()
    {
        var (vm, session) = Create();
        int finished = 0;
        vm.Finished += () => finished++;

        vm.Skip();
        vm.Skip();

        Assert.Equal("Player 007", session.Name);
        Assert.Equal(1, finished);
    }

    [Fact]
    public void Skip_AfterTheNameIsChosen_KeepsTheName()
    {
        var (vm, session) = Create();
        GoToNamePrompt(vm);
        vm.NameInput = "Kel";
        vm.ConfirmName();

        vm.Skip();

        Assert.Equal("Kel", session.Name);
    }

    [Fact]
    public void ReadingToTheEnd_Finishes()
    {
        var (vm, _) = Create();
        bool finished = false;
        vm.Finished += () => finished = true;
        GoToNamePrompt(vm);
        vm.NameInput = "Kel";
        vm.ConfirmName();

        vm.Advance(); // Player: …?
        Assert.False(finished);
        vm.Advance(); // Mane-san: You're in luck!
        Assert.False(finished);
        vm.Advance(); // past the last line

        Assert.True(finished);
    }
}
