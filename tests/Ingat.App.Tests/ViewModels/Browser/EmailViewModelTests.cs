using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Browser;

public class EmailViewModelTests
{
    [Fact]
    public void Inbox_ContainsTheDailyObjectiveMail()
    {
        var email = new EmailViewModel(new NoteService());

        Assert.Equal(new[] { "Inbox", "Reports", "Spam" }, email.Folders.Select(f => f.Name));
        Assert.Single(email.Messages);
        Assert.Equal("Daily Objective", email.Messages[0].Subject);
    }

    [Fact]
    public void ReportsAndSpam_AreEmpty()
    {
        var email = new EmailViewModel(new NoteService());

        email.Folders.First(f => f.Name == "Reports").SelectCommand.Execute(null);
        Assert.True(email.IsFolderEmpty);

        email.Folders.First(f => f.Name == "Spam").SelectCommand.Execute(null);
        Assert.True(email.IsFolderEmpty);
    }

    [Fact]
    public void OpeningAMail_ShowsItAndBackReturnsToTheList()
    {
        var email = new EmailViewModel(new NoteService());

        email.OpenMessageCommand.Execute(email.Messages[0]);
        Assert.True(email.IsReading);
        Assert.False(email.IsListVisible);

        email.BackCommand.Execute(null);
        Assert.False(email.IsReading);
        Assert.True(email.IsListVisible);
    }

    [Fact]
    public void CopyingObjectives_PutsThemOnTheNote_AndShowsItAgain()
    {
        var note = new NoteService();
        note.Dismiss();
        var email = new EmailViewModel(note);

        email.OpenMessageCommand.Execute(email.Messages[0]);
        email.CopyObjectivesCommand.Execute(null);

        Assert.True(note.IsVisible);
        Assert.Contains("1. Placeholder task 1", note.Text);
        Assert.Contains("3. Placeholder task 3", note.Text);
        Assert.Equal("Copied to your note.", email.StatusText);
    }
}