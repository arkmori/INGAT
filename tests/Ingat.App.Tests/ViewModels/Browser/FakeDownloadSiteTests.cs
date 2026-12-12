using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Tutorial;
using Ingat.App.ViewModels.Windows;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Browser;

public sealed class FakeDownloadSiteTests
{
    // A browser that opens with the update prompt, with the tutorial waiting for the update challenge
    private static (BrowserViewModel Browser, TutorialViewModel Tutorial) Create()
    {
        var tutorial = new TutorialViewModel();
        tutorial.Begin();
        tutorial.NextCommand.Execute(null); // desktop reply
        tutorial.NextCommand.Execute(null); // open browser instruction

        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var mailbox = new MailboxService(new InMemoryMailTemplates(), logistics, () => 1);
        var browser = new BrowserViewModel(new TextWindowViewModel("System", new[] { "placeholder" }),
            new EmailViewModel(new NoteService(), mailbox), showUpdatePrompt: true, tutorial: tutorial);
        return (browser, tutorial);
    }

    private static void ClickADownloadButton(BrowserViewModel browser)
    {
        browser.AcceptUpdateCommand.Execute(null);
        browser.DownloadButtons[3].Command.Execute(null);
    }

    private static FakeDownloadSiteViewModel Site(BrowserViewModel browser) =>
        (FakeDownloadSiteViewModel)browser.Tabs.Single(t => t.Key == BrowserViewModel.DownloadSiteKey).Content;

    [Fact]
    public void AnyDownloadButton_OpensTheMegaByteWarehouseTab_InFront()
    {
        var (browser, _) = Create();

        ClickADownloadButton(browser);

        var tab = browser.Tabs.Last();
        Assert.Equal("Mega Byte Warehouse", tab.Title);
        Assert.True(tab.CanClose);
        Assert.True(tab.IsActive);
        Assert.True(browser.IsDownloadSiteActive);
        Assert.Equal(FakeDownloadSiteViewModel.Url, browser.AddressText);
    }

    [Fact]
    public void WhileTheWarehouseTabIsInFront_TheUpdateSiteDoesNotCoverIt()
    {
        var (browser, _) = Create();

        ClickADownloadButton(browser);

        Assert.False(browser.ShowFakeUpdateSite);
        Assert.True(browser.IsBrowserPageVisible);
    }

    [Fact]
    public void ClosingTheTab_ShowsTheUpdateSiteAgain()
    {
        var (browser, _) = Create();
        ClickADownloadButton(browser);

        browser.Tabs.Last().CloseCommand.Execute(null);

        Assert.DoesNotContain(browser.Tabs, t => t.Key == BrowserViewModel.DownloadSiteKey);
        Assert.True(browser.ShowFakeUpdateSite);
        Assert.False(browser.IsBrowserPageVisible);
    }

    [Fact]
    public void ADecoyButton_BringsInManeSan_WhoThenPointsAtTheRealOne()
    {
        var (browser, tutorial) = Create();
        ClickADownloadButton(browser);
        Assert.Equal(TutorialStep.AdSiteChallenge, tutorial.Step);

        Site(browser).FakeButtonCommand.Execute("Free download");

        Assert.Equal(TutorialStep.AdSiteWrongButton, tutorial.Step);
        Assert.True(tutorial.ShowDialogue);
        Assert.True(browser.HasThreatFeedback);

        tutorial.NextCommand.Execute(null);

        Assert.Equal(TutorialStep.AdSiteFindReal, tutorial.Step);
        Assert.Equal(new[] { TutorialIds.AdRealButton }, tutorial.Targets);
    }

    [Fact]
    public void TheRealButton_ClosesTheTab_AndTheTutorialMovesOn()
    {
        var (browser, tutorial) = Create();
        ClickADownloadButton(browser);
        Site(browser).FakeButtonCommand.Execute("Free download");
        tutorial.NextCommand.Execute(null);

        Site(browser).RealButtonCommand.Execute(null);

        Assert.DoesNotContain(browser.Tabs, t => t.Key == BrowserViewModel.DownloadSiteKey);
        Assert.Equal(TutorialStep.UpdateDownloadCaught, tutorial.Step);
    }

    [Fact]
    public void TheRealButton_CanBeClickedFirst()
    {
        var (browser, tutorial) = Create();
        ClickADownloadButton(browser);

        Site(browser).RealButtonCommand.Execute(null);

        Assert.Equal(TutorialStep.UpdateDownloadCaught, tutorial.Step);
    }
}
