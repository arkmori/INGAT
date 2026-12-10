using Ingat.Application.DTOs;
using Ingat.Application.Services;
using Ingat.Domain.Enums;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.Infrastructure.Tests.Mail;

public class MailboxServiceTests
{
    private static readonly InMemoryMailTemplates Templates = new();

    private static (LogisticsRunService Run, MailboxService Mailbox) Create(int seed = 42)
    {
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        return (run, new MailboxService(Templates, run, () => seed));
    }

    // Decides every pending order and moves on to the next shift
    private static void NextShift(LogisticsRunService run)
    {
        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList()) run.Decide(order.Id, true);
        run.EndShift();
        run.ContinueToNextShift();
    }

    private static IReadOnlyList<MailDto> ShiftMails(MailboxService mailbox, int shift) =>
        mailbox.GetAll().Where(m => m.Shift == shift).ToList();

    [Fact]
    public void TemplatePool_IsBigEnough_AndOnlyUsesFictionalAddresses()
    {
        foreach (var category in Enum.GetValues<MailCategory>())
            Assert.True(Templates.Templates.Count(t => t.Category == category) >= 8);

        Assert.Equal(Templates.Templates.Count, Templates.Templates.Select(t => t.Id).Distinct().Count());
        Assert.All(Templates.Templates, t => Assert.True(t.Body.Count > 0));
        Assert.All(Templates.Templates, t => Assert.True(
            t.SenderAddress.EndsWith(".example") || t.SenderAddress.EndsWith("@ingatmail.com")));
    }

    [Fact]
    public void EveryShift_DeliversFiveToNineMails_WithEveryKind()
    {
        var (run, mailbox) = Create();

        for (int shift = 1; shift <= 5; shift++)
        {
            var mails = ShiftMails(mailbox, shift);
            Assert.True(mails.Count >= 5 && mails.Count <= 9);
            foreach (var category in Enum.GetValues<MailCategory>())
                Assert.Contains(mails, m => m.Category == category);
            if (shift < 5) NextShift(run);
        }
    }

    [Fact]
    public void Mails_AreOnlyDeliveredToTheInboxOrSpamFolder()
    {
        var (_, mailbox) = Create();

        var inbox = mailbox.GetMessages("Inbox");
        var spam = mailbox.GetMessages("Spam");

        Assert.Equal(mailbox.GetAll().Count, inbox.Count + spam.Count);
        Assert.Empty(mailbox.GetMessages("Reports"));
    }

    [Fact]
    public void SomeJunkSlipsIntoTheInbox_AndSomePhishingIsCaught()
    {
        // The pool itself decides this, so check it there
        Assert.Contains(Templates.Templates, t => t.Category == MailCategory.Phishing && t.Folder == MailFolder.Inbox);
        Assert.Contains(Templates.Templates, t => t.Category == MailCategory.Phishing && t.Folder == MailFolder.Spam);
        Assert.Contains(Templates.Templates, t => t.Category == MailCategory.Spam && t.Folder == MailFolder.Inbox);
        Assert.Contains(Templates.Templates, t => t.Category == MailCategory.Advertisement && t.Folder == MailFolder.Spam);
    }

    [Fact]
    public void TheSameSeed_GivesTheSameMails_AndAnotherSeedGivesOthers()
    {
        var (runA, a) = Create(seed: 7);
        var (runB, b) = Create(seed: 7);
        var (runC, c) = Create(seed: 8);
        for (int i = 0; i < 4; i++) { NextShift(runA); NextShift(runB); NextShift(runC); }

        var idsA = a.GetAll().Select(m => (m.Id, m.MinuteOfDay)).ToList();

        Assert.Equal(idsA, b.GetAll().Select(m => (m.Id, m.MinuteOfDay)).ToList());
        Assert.False(idsA.SequenceEqual(c.GetAll().Select(m => (m.Id, m.MinuteOfDay))));
    }

    [Fact]
    public void NoMail_IsDeliveredTwice_InOneRun()
    {
        var (run, mailbox) = Create();
        for (int i = 0; i < 4; i++) NextShift(run);

        var templates = mailbox.GetAll().Select(m => m.Id.Split('@')[0]).ToList();

        Assert.Equal(templates.Count, templates.Distinct().Count());
    }

    [Fact]
    public void MailsOfFutureShifts_AppearOnlyWhenTheShiftStarts()
    {
        var (run, mailbox) = Create();
        var first = mailbox.GetAll().Count;
        Assert.All(mailbox.GetAll(), m => Assert.Equal(1, m.Shift));

        NextShift(run);

        Assert.True(mailbox.GetAll().Count > first);
        Assert.Contains(mailbox.GetAll(), m => m.Shift == 2);
        Assert.DoesNotContain(mailbox.GetAll(), m => m.Shift == 3);
    }

    [Fact]
    public void NewestMailsComeFirst()
    {
        var (run, mailbox) = Create();
        NextShift(run);

        var inbox = mailbox.GetMessages("Inbox");

        Assert.Equal(inbox.OrderByDescending(m => m.Shift).ThenByDescending(m => m.MinuteOfDay).ToList(), inbox);
        Assert.Equal(2, inbox[0].Shift);
    }

    [Fact]
    public void MailTimes_AreInsideTheWorkday_AndShowTheDay()
    {
        var (_, mailbox) = Create();

        Assert.All(mailbox.GetAll(), m => Assert.True(m.MinuteOfDay >= 360 && m.MinuteOfDay < 1080));
        Assert.All(mailbox.GetAll(), m => Assert.StartsWith("Mon ", m.SentText));
    }

    [Fact]
    public void Changed_IsRaised_WhenANewShiftStartsOrTheRunResets()
    {
        var (run, mailbox) = Create();
        int raised = 0;
        mailbox.Changed += () => raised++;

        foreach (var order in run.GetOrders().Where(o => o.CanDecide).ToList()) run.Decide(order.Id, true);
        run.EndShift();
        Assert.Equal(0, raised);                  // results are showing, the shift has not moved yet

        run.ContinueToNextShift();
        Assert.Equal(1, raised);

        run.Reset();
        Assert.Equal(2, raised);
    }

    [Fact]
    public void Reset_StartsANewRun_WithANewDraw()
    {
        int next = 100;
        var run = new LogisticsRunService(new InMemoryLogisticsSeed());
        var mailbox = new MailboxService(Templates, run, () => next++);
        var before = mailbox.GetAll().Select(m => m.Id).ToList();

        run.Reset();
        var after = mailbox.GetAll();

        Assert.All(after, m => Assert.Equal(1, m.Shift));
        Assert.False(before.SequenceEqual(after.Select(m => m.Id)));
    }
}
