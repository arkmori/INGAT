namespace Ingat.App.ViewModels.Tutorial;

/// <summary>Things the player does (or the game shows) that the tutorial waits for.</summary>
public enum TutorialEvent
{
    BrowserOpened,           // the INGAT window opened ("the computer is on")
    CreateAccountScreenShown,
    CreateAccountCancelled,  // back to the login screen without an account
    WeakPasswordRejected,    // the user name was fine but the password was not strong enough
    AccountCreated,
    LoggedIn,
    LoginPhishingDomainShown,
    LoginPhishingCompleted,
    EmailsOpened,
    ObjectivesCopied,
    ObjectivesMailOpened,
    OrdersOpened,
    InventoryOpened,
    ReportsOpened,
    AllObjectivesComplete,
    TicketsOpened,           // the Tickets button in the sidebar was clicked
    UpdatePromptShown,       // the "browser update" challenge popped up
    UpdatePromptDismissed,   // "Remind me later"
    UpdateDownloadClicked,   // a download button on the fake update site
    UpdateSiteClosed,        // "Return to INGAT" on the fake update site
    TicketOpened,            // the ticket card was clicked
    TicketAnswered,          // an answer was picked on a ticket
}

/// <summary>What the game screens use to tell the tutorial something happened. Safe to ignore when no tutorial runs.</summary>
public interface ITutorialEvents
{
    void Report(TutorialEvent tutorialEvent);

    /// <summary>True while the first ticket must stay closed until the player clicks it.</summary>
    bool ConcealFirstTicket { get; }

    event Action? StepChanged;
}

public sealed class NullTutorialEvents : ITutorialEvents
{
    public static readonly NullTutorialEvents Instance = new();

    public void Report(TutorialEvent tutorialEvent) { }
    public bool ConcealFirstTicket => false;
    public event Action? StepChanged { add { } remove { } }
}

/// <summary>Ids that Views put on the controls the tutorial can spotlight (TutorialTarget.Id).</summary>
public static class TutorialIds
{
    public const string DesktopIngatIcon = "desktop-ingat-icon";
    public const string LoginCreateButton = "login-create-button";
    public const string LoginForm = "login-form";
    public const string CreateForm = "create-form";
    public const string NavTickets = "nav-tickets";
    public const string UpdatePrompt = "update-prompt";
    public const string UpdateSite = "update-site";
    public const string UpdateSiteReturn = "update-site-return";
    public const string FirstTicket = "first-ticket";
    public const string BrowserEmails = "browser-emails";
    public const string LoginAddressBar = "login-address-bar";
    public const string NavOrders = "nav-orders";
    public const string NavInventory = "nav-inventory";
    public const string NavReports = "nav-reports";
    public const string CopyObjectives = "copy-objectives";
    public const string ObjectiveMail = "objective-mail";
}
