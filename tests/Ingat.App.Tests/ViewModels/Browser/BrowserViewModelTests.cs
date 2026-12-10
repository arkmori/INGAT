using Ingat.App.Services;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Windows;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Browser;

public class BrowserViewModelTests
{
    private static BrowserViewModel Create()
    {
        var logistics = new LogisticsRunService(new InMemoryLogisticsSeed());
        var mailbox = new MailboxService(new InMemoryMailTemplates(), logistics, () => 1);
        return new(new TextWindowViewModel("System", new[] { "placeholder" }),
            new EmailViewModel(new NoteService(), mailbox), logistics);
    }

    [Fact]
    public void Startup_HasIngatAndEmailsTabs_WithIngatActive()
    {
        var browser = Create();

        Assert.Equal(new[] { "INGAT", "Emails" }, browser.Tabs.Select(t => t.Title));
        Assert.Equal("https://ingat.system.com", browser.Tabs[0].Url);
        Assert.Equal("https://ingatmail.com", browser.Tabs[1].Url);
        Assert.True(browser.Tabs[0].IsActive);
        Assert.Equal("https://ingat.system.com", browser.AddressText);
    }

    [Fact]
    public void SelectingATab_UpdatesTheAddressBar()
    {
        var browser = Create();

        browser.Tabs[1].SelectCommand.Execute(null);

        Assert.False(browser.Tabs[0].IsActive);
        Assert.True(browser.Tabs[1].IsActive);
        Assert.Equal("https://ingatmail.com", browser.AddressText);
    }

    [Fact]
    public void OpeningInventoryTwice_CreatesOnlyOneTab_AndSelectsIt()
    {
        var browser = Create();

        browser.OpenInventoryCommand.Execute(null);
        browser.Tabs[0].SelectCommand.Execute(null);
        browser.OpenInventoryCommand.Execute(null);

        Assert.Equal(3, browser.Tabs.Count);
        Assert.Equal("Inventory", browser.ActiveTab!.Title);
        Assert.Equal("https://ingat.inventory.com", browser.AddressText);
    }

    [Fact]
    public void StartupTabs_CannotBeClosed_ButInventoryCan()
    {
        var browser = Create();

        browser.Tabs[0].CloseCommand.Execute(null);
        browser.Tabs[1].CloseCommand.Execute(null);
        Assert.Equal(2, browser.Tabs.Count);

        browser.OpenInventoryCommand.Execute(null);
        browser.Tabs[2].CloseCommand.Execute(null);

        Assert.Equal(2, browser.Tabs.Count);
        Assert.NotNull(browser.ActiveTab);
    }

    [Fact]
    public void NewTabMenu_ClosesAfterOpeningInventory()
    {
        var browser = Create();
        browser.ToggleNewTabMenuCommand.Execute(null);
        Assert.True(browser.IsNewTabMenuOpen);

        browser.OpenInventoryCommand.Execute(null);

        Assert.False(browser.IsNewTabMenuOpen);
    }
}