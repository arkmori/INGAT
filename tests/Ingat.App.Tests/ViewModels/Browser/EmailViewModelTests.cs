using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Browser;

public class EmailViewModelTests
{
    private sealed record Setup(EmailViewModel Email, LogisticsRunService Run, MailboxService Mailbox, NoteService Note);

    private static Setup Create()
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var mailbox = new MailboxService(new InMemoryMailTemplates(), run, () => 1);
        var note = new NoteService();
        return new Setup(new EmailViewModel(note, mailbox), run, mailbox, note);
    }

    private static int TotalMails(EmailViewModel email)
    {
        int total = 0;
        foreach (var folder in email.Folders)
        {
            folder.SelectCommand.Execute(null);
            total += email.Messages.Count;
        }
        email.Folders[0].SelectCommand.Execute(null);
        return total;
    }

    [Fact]
    public void Inbox_KeepsTheDailyObjectiveOnTop_AndHoldsTheMailsOfShiftOne()
    {
        var s = Create();

        Assert.Equal(new[] { "Inbox", "Reports", "Spam" }, s.Email.Folders.Select(f => f.Name));
        Assert.Equal("Daily Objective", s.Email.Messages[0].Subject);
        Assert.True(s.Email.Messages.Count > 1);
    }

    [Fact]
    public void EveryDeliveredMail_ShowsUpInTheInboxOrSpamFolder()
    {
        var s = Create();

        Assert.Equal(1 + s.Mailbox.GetAll().Count, TotalMails(s.Email));
    }

    [Fact]
    public void Reports_IsEmpty()
    {
        var s = Create();

        s.Email.Folders.First(f => f.Name == "Reports").SelectCommand.Execute(null);

        Assert.True(s.Email.IsFolderEmpty);
    }

    [Fact]
    public void NewMailsArrive_WhenTheNextShiftStarts()
    {
        var s = Create();
        int before = TotalMails(s.Email);

        foreach (var order in s.Run.GetOrders().Where(o => o.CanDecide).ToList()) s.Run.Decide(order.Id, true);
        s.Run.EndShift();
        s.Run.ContinueToNextShift();

        Assert.True(TotalMails(s.Email) > before);
        Assert.Equal("Daily Objective", s.Email.Messages[0].Subject);   // still pinned
    }

    [Fact]
    public void ANewRun_StartsWithAFreshMailbox()
    {
        var s = Create();
        foreach (var order in s.Run.GetOrders().Where(o => o.CanDecide).ToList()) s.Run.Decide(order.Id, true);
        s.Run.EndShift();
        s.Run.ContinueToNextShift();

        s.Run.Reset();

        Assert.Equal(1 + s.Mailbox.GetAll().Count, TotalMails(s.Email));
        Assert.All(s.Mailbox.GetAll(), m => Assert.Equal(1, m.Shift));
    }

    [Fact]
    public void AMailWithAnAttachment_ShowsItsName()
    {
        var withFile = new EmailMessage("Inbox", "A", "a@x.example", "S", "Mon 09:00", new[] { "b" }, Array.Empty<string>(), "invoice.pdf.exe");
        var without = withFile with { Attachment = null };

        Assert.True(withFile.HasAttachment);
        Assert.False(without.HasAttachment);
    }

    [Fact]
    public void OpeningAMail_ShowsItAndBackReturnsToTheList()
    {
        var s = Create();

        s.Email.OpenMessageCommand.Execute(s.Email.Messages[1]);
        Assert.True(s.Email.IsReading);
        Assert.False(s.Email.IsListVisible);

        s.Email.BackCommand.Execute(null);
        Assert.False(s.Email.IsReading);
        Assert.True(s.Email.IsListVisible);
    }

    [Fact]
    public void CopyingObjectives_PutsThemOnTheNote_AndShowsItAgain()
    {
        var s = Create();
        s.Note.Dismiss();

        s.Email.OpenMessageCommand.Execute(s.Email.Messages[0]);
        s.Email.CopyObjectivesCommand.Execute(null);

        Assert.True(s.Note.IsVisible);
        Assert.Contains("1. Placeholder task 1", s.Note.Text);
        Assert.Contains("3. Placeholder task 3", s.Note.Text);
        Assert.Equal("Copied to your note.", s.Email.StatusText);
    }

    [Fact]
    public void AfterDispose_TheViewStopsFollowingTheMailbox()
    {
        var s = Create();
        s.Email.Dispose();
        int before = s.Email.Messages.Count;

        foreach (var order in s.Run.GetOrders().Where(o => o.CanDecide).ToList()) s.Run.Decide(order.Id, true);
        s.Run.EndShift();
        s.Run.ContinueToNextShift();

        Assert.Equal(before, s.Email.Messages.Count);
    }
}
