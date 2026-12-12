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
    TicketsOpened,           // the Tickets button in the sidebar was clicked
    UpdatePromptShown,       // the "browser update" challenge popped up
    UpdatePromptDismissed,   // "Remind me later"
    UpdateDownloadClicked,   // a download button on the fake update site (opens the Mega Byte Warehouse tab)
    AdSiteWrongButton,       // an ad or decoy button on the Mega Byte Warehouse tab
    AdSiteRealButton,        // the genuine download button in the middle of that tab
    UpdateSiteClosed,        // "Return to INGAT" on the fake update site
    TicketOpened,            // the ticket card was clicked
    TicketAnswered,          // an answer was picked on a ticket
    PhishingDomainRestored,
    EmailTabOpened,
    ObjectiveMailOpened,
    ObjectivesCopied,
    OrdersOpened,
    OrderCheckOpened,
    OrderDecisionMade,
    InventoryOpened,
    ReportsOpened,
    DailyReportGenerated,
    ShiftEndClicked,
    TutorialShiftEnded,
}

/// <summary>What the game screens use to tell the tutorial something happened. Safe to ignore when no tutorial runs.</summary>
public interface ITutorialEvents
{
    void Report(TutorialEvent tutorialEvent);

    /// <summary>True while the first ticket must stay closed until the player clicks it.</summary>
    bool ConcealFirstTicket { get; }

    event Action? StepChanged;

    /// <summary>Raised once when the player gets through the last step (not when the tutorial is skipped).</summary>
    event Action? Completed;
}

public sealed class NullTutorialEvents : ITutorialEvents
{
    public static readonly NullTutorialEvents Instance = new();

    public void Report(TutorialEvent tutorialEvent) { }
    public bool ConcealFirstTicket => false;
    public event Action? StepChanged { add { } remove { } }
    public event Action? Completed { add { } remove { } }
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
    public const string AdSite = "ad-site";
    public const string AdRealButton = "ad-real-button";
    public const string FirstTicket = "first-ticket";
    public const string EmailTab = "email-tab";
    public const string ObjectiveMail = "objective-mail";
    public const string CopyObjectives = "copy-objectives";
    public const string NavOrders = "nav-orders";
    public const string NavInventory = "nav-inventory";
    public const string NavReports = "nav-reports";
    public const string FirstOrderCheck = "first-order-check";
    public const string OrderComparison = "order-comparison";
    public const string OrderDecisionArea = "order-decision-area";
    public const string OrderFlagArea = "order-flag-area";
    public const string GenerateReport = "generate-report";
    public const string EndShift = "end-shift";
    public const string Logout = "logout";
}
