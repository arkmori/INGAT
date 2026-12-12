using System.Windows.Input;

namespace Ingat.App.ViewModels.Tutorial;

public enum TutorialStep
{
    Off,
    Intro,
    DesktopReply,
    OpenBrowser,
    UpdateChallenge,
    UpdateClosedOk,
    AdSiteChallenge,
    AdSiteWrongButton,
    AdSiteFindReal,
    UpdateDownloadCaught,
    UpdateDownloadReply,
    UpdateLeaveSite,
    UpdateSafety,
    OpenCreateAccount,
    CreateAccount,
    PhishingDomainInstruction,
    ExplainPhishing,
    LogIn,
    OpenEmails,
    OpenObjectiveMail,
    CopyObjectives,
    ExplorePagesPrompt,
    ExplorePages,
    TicketsInstruction,
    AnswerTicket,
    OrdersInstruction,
    CompareOrder,
    InventoryInstruction,
    ReportsInstruction,
    EndShiftInstruction,
    LogoutInstruction,
    AfterShiftQuestion,
    AfterShiftReply,
    AfterShiftPraise,
    Done,
}

public sealed record TutorialChoice(string Text, ICommand Command);

public sealed class TutorialViewModel : ViewModelBase, ITutorialEvents
{
    public const string ManeSan = "Mane-san";

    private static readonly IReadOnlyList<string> NoTargets = Array.Empty<string>();

    private readonly HashSet<TutorialEvent> _explainedPages = new();
    private TutorialStep _step = TutorialStep.Off;
    private bool _weakPassword;
    private string _speaker = ManeSan;
    private string _text = "";
    private string _hint = "";
    private IReadOnlyList<string> _targets = NoTargets;
    private bool _showDialogue;
    private bool _showChoices;
    private bool _showNext;

    public TutorialViewModel()
    {
        Choices = Array.Empty<TutorialChoice>();
        NextCommand = new RelayCommand(Next);
        SkipCommand = new RelayCommand(Skip);
    }

    public event Action? StepChanged;
    public event Action? Completed;

    public TutorialStep Step => _step;
    public bool IsActive => _step is not (TutorialStep.Off or TutorialStep.Done);
    public bool IsBlocking => IsActive && _step != TutorialStep.ExplorePages;
    public bool TapToContinue => _step is TutorialStep.Intro or TutorialStep.DesktopReply;
    public bool IsFinished => _step == TutorialStep.Done;
    public string Speaker { get => _speaker; private set => SetProperty(ref _speaker, value); }
    public string Text { get => _text; private set => SetProperty(ref _text, value); }
    public string Hint { get => _hint; private set { if (SetProperty(ref _hint, value)) OnPropertyChanged(nameof(HasHint)); } }
    public bool HasHint => _hint.Length > 0;
    public IReadOnlyList<string> Targets { get => _targets; private set => SetProperty(ref _targets, value); }
    public bool ShowDialogue { get => _showDialogue; private set => SetProperty(ref _showDialogue, value); }
    public bool ShowChoices { get => _showChoices; private set => SetProperty(ref _showChoices, value); }
    public bool ShowNext { get => _showNext; private set => SetProperty(ref _showNext, value); }
    public IReadOnlyList<TutorialChoice> Choices { get; }
    public ICommand NextCommand { get; }
    public ICommand SkipCommand { get; }
    public bool ConcealFirstTicket => _step == TutorialStep.TicketsInstruction;

    public void Begin()
    {
        _weakPassword = false;
        _explainedPages.Clear();
        GoTo(TutorialStep.Intro);
    }

    public void Skip()
    {
        if (IsActive) GoTo(TutorialStep.Done);
    }

    public void Reset()
    {
        if (_step != TutorialStep.Off) GoTo(TutorialStep.Off);
    }

    public void Report(TutorialEvent e)
    {
        switch (_step, e)
        {
            case (TutorialStep.OpenBrowser, TutorialEvent.BrowserOpened):
                GoTo(TutorialStep.OpenCreateAccount);
                break;
            case (TutorialStep.OpenBrowser, TutorialEvent.UpdatePromptShown):
                GoTo(TutorialStep.UpdateChallenge);
                break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdatePromptDismissed):
                GoTo(TutorialStep.UpdateSafety);
                break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdateDownloadClicked):
                GoTo(TutorialStep.AdSiteChallenge);
                break;
            case (TutorialStep.AdSiteChallenge, TutorialEvent.AdSiteWrongButton):
                GoTo(TutorialStep.AdSiteWrongButton);
                break;
            case (TutorialStep.AdSiteChallenge, TutorialEvent.AdSiteRealButton):
            case (TutorialStep.AdSiteFindReal, TutorialEvent.AdSiteRealButton):
                GoTo(TutorialStep.UpdateDownloadCaught);
                break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdateSiteClosed):
                GoTo(TutorialStep.UpdateClosedOk);
                break;
            case (TutorialStep.UpdateLeaveSite, TutorialEvent.UpdateSiteClosed):
                GoTo(TutorialStep.OpenCreateAccount);
                break;
            case (TutorialStep.OpenCreateAccount, TutorialEvent.CreateAccountScreenShown):
                _weakPassword = false;
                GoTo(TutorialStep.CreateAccount);
                break;
            case (TutorialStep.CreateAccount, TutorialEvent.WeakPasswordRejected):
                _weakPassword = true;
                GoTo(TutorialStep.CreateAccount);
                break;
            case (TutorialStep.CreateAccount, TutorialEvent.CreateAccountCancelled):
                GoTo(TutorialStep.OpenCreateAccount);
                break;
            case (TutorialStep.CreateAccount, TutorialEvent.AccountCreated):
                GoTo(TutorialStep.PhishingDomainInstruction);
                break;
            case (TutorialStep.PhishingDomainInstruction, TutorialEvent.PhishingDomainRestored):
                GoTo(TutorialStep.ExplainPhishing);
                break;
            case (TutorialStep.LogIn, TutorialEvent.LoggedIn):
                GoTo(TutorialStep.OpenEmails);
                break;
            case (TutorialStep.OpenEmails, TutorialEvent.EmailTabOpened):
                GoTo(TutorialStep.OpenObjectiveMail);
                break;
            case (TutorialStep.OpenObjectiveMail, TutorialEvent.ObjectiveMailOpened):
                GoTo(TutorialStep.CopyObjectives);
                break;
            case (TutorialStep.CopyObjectives, TutorialEvent.ObjectivesCopied):
                GoTo(TutorialStep.ExplorePagesPrompt);
                break;
            case (TutorialStep.ExplorePages, TutorialEvent.TicketsOpened) when _explainedPages.Add(e):
                GoTo(TutorialStep.TicketsInstruction);
                break;
            case (TutorialStep.TicketsInstruction, TutorialEvent.TicketOpened):
                GoTo(TutorialStep.AnswerTicket);
                break;
            case (TutorialStep.AnswerTicket, TutorialEvent.TicketAnswered):
                GoTo(TutorialStep.ExplorePages);
                break;
            case (TutorialStep.ExplorePages, TutorialEvent.OrdersOpened) when _explainedPages.Add(e):
                GoTo(TutorialStep.OrdersInstruction);
                break;
            case (TutorialStep.OrdersInstruction, TutorialEvent.OrderCheckOpened):
                GoTo(TutorialStep.CompareOrder);
                break;
            case (TutorialStep.CompareOrder, TutorialEvent.OrderDecisionMade):
                GoTo(TutorialStep.ExplorePages);
                break;
            case (TutorialStep.ExplorePages, TutorialEvent.InventoryOpened) when _explainedPages.Add(e):
                GoTo(TutorialStep.InventoryInstruction);
                break;
            case (TutorialStep.ExplorePages, TutorialEvent.ReportsOpened) when _explainedPages.Add(e):
                GoTo(TutorialStep.ReportsInstruction);
                break;
            case (TutorialStep.ReportsInstruction, TutorialEvent.DailyReportGenerated):
            case (TutorialStep.ExplorePages, TutorialEvent.DailyReportGenerated):
                GoTo(TutorialStep.EndShiftInstruction);
                break;
            case (TutorialStep.EndShiftInstruction, TutorialEvent.ShiftEndClicked):
                GoTo(TutorialStep.LogoutInstruction);
                break;
            case (TutorialStep.EndShiftInstruction, TutorialEvent.TutorialShiftEnded):
            case (TutorialStep.LogoutInstruction, TutorialEvent.TutorialShiftEnded):
                GoTo(TutorialStep.AfterShiftQuestion);
                break;
        }
    }

    private void Next()
    {
        switch (_step)
        {
            case TutorialStep.Intro: GoTo(TutorialStep.DesktopReply); break;
            case TutorialStep.DesktopReply: GoTo(TutorialStep.OpenBrowser); break;
            case TutorialStep.UpdateClosedOk: GoTo(TutorialStep.OpenCreateAccount); break;
            case TutorialStep.AdSiteWrongButton: GoTo(TutorialStep.AdSiteFindReal); break;
            case TutorialStep.UpdateDownloadCaught: GoTo(TutorialStep.UpdateDownloadReply); break;
            case TutorialStep.UpdateDownloadReply: GoTo(TutorialStep.UpdateLeaveSite); break;
            case TutorialStep.UpdateSafety: GoTo(TutorialStep.OpenCreateAccount); break;
            case TutorialStep.ExplainPhishing: GoTo(TutorialStep.LogIn); break;
            case TutorialStep.ExplorePagesPrompt: GoTo(TutorialStep.ExplorePages); break;
            case TutorialStep.InventoryInstruction: GoTo(TutorialStep.ExplorePages); break;
            case TutorialStep.ReportsInstruction: GoTo(TutorialStep.ExplorePages); break;
            case TutorialStep.AfterShiftQuestion: GoTo(TutorialStep.AfterShiftReply); break;
            case TutorialStep.AfterShiftReply: GoTo(TutorialStep.AfterShiftPraise); break;
            case TutorialStep.AfterShiftPraise:
                GoTo(TutorialStep.Done);
                Completed?.Invoke();
                break;
        }
    }

    private void GoTo(TutorialStep step)
    {
        _step = step;
        bool dialogue = true, next = false;
        string speaker = ManeSan, text = "", hint = "";
        IReadOnlyList<string> targets = NoTargets;

        switch (step)
        {
            case TutorialStep.Intro:
                text = "This is your desktop. As you can see, it's pretty bare; after all, we don't want anyone slacking. HA HA HA";
                break;
            case TutorialStep.DesktopReply:
                speaker = "Player";
                text = "…";
                break;
            case TutorialStep.OpenBrowser:
                text = "Ahem. Since this is your first time, let me walk you through your workflow. Open the browser.";
                targets = new[] { TutorialIds.DesktopIngatIcon };
                break;
            case TutorialStep.UpdateChallenge:
                dialogue = false;
                targets = new[] { TutorialIds.UpdatePrompt, TutorialIds.UpdateSite };
                break;
            case TutorialStep.UpdateClosedOk:
                text = "Good work. It seems like I chose right, after all.";
                next = true;
                break;
            case TutorialStep.AdSiteChallenge:
                dialogue = false;
                targets = new[] { TutorialIds.AdSite };
                break;
            case TutorialStep.AdSiteWrongButton:
                text = "Hey, that's the wrong button! Almost everything on a site like this is bait: fake buttons, fake alerts and fake prizes, all made to get you to click.";
                next = true;
                break;
            case TutorialStep.AdSiteFindReal:
                text = "Look closer. The genuine download button is the big green one in the middle. Click that one.";
                hint = "Click the big green button in the middle.";
                targets = new[] { TutorialIds.AdRealButton };
                break;
            case TutorialStep.UpdateDownloadCaught:
                text = "That was the real download button. But whoa there, don't download anything. It seems like somebody's trying to hijack our operations.";
                next = true;
                break;
            case TutorialStep.UpdateDownloadReply:
                speaker = "Player";
                text = "Sorry, won't happen again.";
                next = true;
                break;
            case TutorialStep.UpdateLeaveSite:
                dialogue = false;
                targets = new[] { TutorialIds.UpdateSiteReturn };
                break;
            case TutorialStep.UpdateSafety:
                text = "That's right, don't carelessly download anything to your computer, alright? There's loads of sensitive data there.";
                next = true;
                break;
            case TutorialStep.OpenCreateAccount:
                text = "Create your own admin account. Choose a secure password for yourself. A good one should have at least eight characters, one uppercase letter, one digit, and one special character. Don't forget your credentials; you'll use them every time you clock in for work.";
                hint = "Click Create Account.";
                targets = new[] { TutorialIds.LoginCreateButton };
                break;
            case TutorialStep.CreateAccount:
                text = _weakPassword
                    ? "Choose a secure password with at least eight characters, one uppercase letter, one digit, and one special character."
                    : "Choose your user name and password, then create your admin account.";
                hint = "Fill in the form and create your account.";
                targets = new[] { TutorialIds.CreateForm };
                break;
            case TutorialStep.PhishingDomainInstruction:
                text = "Hold it! The link looks suspicious. Hmm… click the address bar, then press Tab.";
                targets = new[] { "login-address-bar" };
                break;
            case TutorialStep.ExplainPhishing:
                text = "Perfect! Watch out for these phishing domains, you hear? We've been receiving an uptick in cyber attacks, after all.";
                next = true;
                break;
            case TutorialStep.LogIn:
                text = "Log in with your new credentials.";
                hint = "Enter the user name and password you just created.";
                targets = new[] { TutorialIds.LoginForm };
                break;
            case TutorialStep.OpenEmails:
                text = "Click the Emails tab at the top; I'll send your daily objectives there.";
                targets = new[] { TutorialIds.EmailTab };
                break;
            case TutorialStep.OpenObjectiveMail:
                text = "Open the Daily Objective message.";
                targets = new[] { TutorialIds.ObjectiveMail };
                break;
            case TutorialStep.CopyObjectives:
                text = "You can copy the objectives to the Note to Self window at the corner of your screen. To do so, just click the Copy button on the message.";
                targets = new[] { TutorialIds.CopyObjectives };
                break;
            case TutorialStep.ExplorePagesPrompt:
                text = "Perfect! Explore the other pages on the system on your own. I'll explain what you need to do for each of them.";
                next = true;
                break;
            case TutorialStep.ExplorePages:
                dialogue = false;
                break;
            case TutorialStep.TicketsInstruction:
                text = "Part of your responsibility is resolving tech problems for our employees. Answer the query in the ticket.";
                targets = new[] { TutorialIds.FirstTicket };
                break;
            case TutorialStep.AnswerTicket:
                text = "Answer the query in the ticket.";
                targets = new[] { TutorialIds.FirstTicket };
                break;
            case TutorialStep.OrdersInstruction:
                text = "Oh? It seems like there are quite a few backlog orders we haven't approved yet. Inspect each request by clicking the Check in inventory button at the lower portion of each block.";
                targets = new[] { TutorialIds.FirstOrderCheck };
                break;
            case TutorialStep.CompareOrder:
                text = "Compare the two values in the table. If the details match, you can safely accept the order. However, if you find any issues, flag the issue and then deny.";
                targets = new[] { TutorialIds.OrderComparison, TutorialIds.OrderDecisionArea, TutorialIds.OrderFlagArea };
                break;
            case TutorialStep.InventoryInstruction:
                text = "This is today's inventory logs. There isn't much to do here.";
                next = true;
                break;
            case TutorialStep.ReportsInstruction:
                text = "After you're done with all the other objectives, proceed here to generate a report and end your shift.";
                targets = new[] { TutorialIds.GenerateReport };
                next = true;
                break;
            case TutorialStep.EndShiftInstruction:
                text = "Your daily report is ready. Click End shift to finish the tutorial shift.";
                targets = new[] { TutorialIds.EndShift };
                break;
            case TutorialStep.LogoutInstruction:
                text = "Now click Logout to finish your shift.";
                targets = new[] { TutorialIds.Logout };
                break;
            case TutorialStep.AfterShiftQuestion:
                text = "Oh…? Done already?";
                next = true;
                break;
            case TutorialStep.AfterShiftReply:
                speaker = "Player";
                text = "Yes.";
                next = true;
                break;
            case TutorialStep.AfterShiftPraise:
                text = "Good work! Now that you're familiar with the workflow, I'll leave everything in your capable hands.";
                next = true;
                break;
            default:
                dialogue = false;
                break;
        }

        Speaker = speaker;
        Text = text;
        Hint = hint;
        Targets = targets;
        ShowDialogue = dialogue;
        ShowChoices = false;
        ShowNext = next;
        OnPropertyChanged(nameof(Step));
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsBlocking));
        OnPropertyChanged(nameof(TapToContinue));
        OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(ConcealFirstTicket));
        StepChanged?.Invoke();
    }
}
