using System.Windows.Input;

namespace Ingat.App.ViewModels.Tutorial;

public enum TutorialStep
{
    Off, Intro, DesktopSilence, WorkflowIntro, TurnOnComputer, UpdateChallenge, UpdateClosedOk, UpdateWarning, UpdateLeaveSite, UpdateApology,
    OpenCreateAccount, CreateAccount, LogIn, LoginPhishingPrompt, OpenEmails, OpenObjectiveMail, CopyObjectives,
    OpenTickets, OpenTicket, AnswerTicket, OpenOrders, OpenInventory, OpenReports,
    AwaitObjectives, PostLogoutQuestion, TutorialComplete, Done,
}

public sealed record TutorialChoice(string Text, ICommand Command);

/// <summary>Guides the first shift using the Mane-san storyboard and waits for its real objectives to finish.</summary>
public sealed class TutorialViewModel : ViewModelBase, ITutorialEvents
{
    public const string ManeSan = "Mane-san";
    public const string WorkstationLine = "This is your desktop. As you can see, it's pretty bare; after all, we don't want anyone slacking. HA HA HA";
    public const string CreateAccountLine = "Create your own admin account. Choose a secure password for yourself. A good one should have at least eight characters, one uppercase letter, one digit, and one special character. Don't forget your credentials; you'll use them every time you clock in for work.";
    public const string WeakPasswordLine = "Choose a stronger password. It should have at least eight characters, one uppercase letter, one digit, and one special character.";
    public const string UpdateClosedLine = "Good work. It seems like I chose right, after all.";
    public const string UpdateWarningLine = "That's right, don't carelessly download anything to your computer, alright? There's loads of sensitive data there.";
    public const string UpdateDownloadLine = "Whoa there, don't download anything. It seems like somebody's trying to hijack our operations.";
    public const string TicketLine = "Tickets are where employees report tech problems. Open the ticket and answer their question.";
    private static readonly IReadOnlyList<string> NoTargets = Array.Empty<string>();

    private TutorialStep _step = TutorialStep.Off;
    private bool _weakPassword;
    private string _text = "", _hint = "";
    private IReadOnlyList<string> _targets = NoTargets;
    private bool _showDialogue, _showChoices, _showNext;

    public TutorialViewModel()
    {
        Choices = new[] { new TutorialChoice("Yes.", new RelayCommand(Next)) };
        NextCommand = new RelayCommand(Next);
        SkipCommand = new RelayCommand(Skip);
    }

    public event Action? StepChanged;
    public TutorialStep Step => _step;
    public bool IsActive => _step is not (TutorialStep.Off or TutorialStep.Done or TutorialStep.AwaitObjectives);
    public bool IsFinished => _step == TutorialStep.Done;
    public string Speaker => _step is TutorialStep.UpdateApology or TutorialStep.DesktopSilence ? "Player" : ManeSan;
    public string Text { get => _text; private set => SetProperty(ref _text, value); }
    public string Hint { get => _hint; private set { if (SetProperty(ref _hint, value)) OnPropertyChanged(nameof(HasHint)); } }
    public bool HasHint => _hint.Length > 0;
    public IReadOnlyList<string> Targets { get => _targets; private set => SetProperty(ref _targets, value); }
    public bool ShowDialogue { get => _showDialogue; private set => SetProperty(ref _showDialogue, value); }
    public bool ShowChoices { get => _showChoices; private set => SetProperty(ref _showChoices, value); }
    public bool ShowNext { get => _showNext; private set => SetProperty(ref _showNext, value); }
    public bool TapToContinue => _step is TutorialStep.Intro or TutorialStep.DesktopSilence or TutorialStep.WorkflowIntro;
    public IReadOnlyList<TutorialChoice> Choices { get; }
    public ICommand NextCommand { get; }
    public ICommand SkipCommand { get; }
    public bool ConcealFirstTicket => _step == TutorialStep.OpenTicket;

    public void Begin() { _weakPassword = false; GoTo(TutorialStep.Intro); }
    public void Skip() { if (IsActive) GoTo(TutorialStep.Done); }
    public void Reset() { if (_step != TutorialStep.Off) GoTo(TutorialStep.Off); }

    public void Report(TutorialEvent e)
    {
        switch (_step, e)
        {
            case (TutorialStep.TurnOnComputer, TutorialEvent.BrowserOpened): GoTo(TutorialStep.UpdateChallenge); break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdatePromptDismissed): GoTo(TutorialStep.UpdateClosedOk); break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdateDownloadClicked): GoTo(TutorialStep.UpdateLeaveSite); break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdateSiteClosed): GoTo(TutorialStep.UpdateClosedOk); break;
            case (TutorialStep.UpdateLeaveSite, TutorialEvent.UpdateSiteClosed): GoTo(TutorialStep.UpdateApology); break;
            case (TutorialStep.OpenCreateAccount, TutorialEvent.CreateAccountScreenShown):
            case (TutorialStep.LogIn, TutorialEvent.CreateAccountScreenShown): _weakPassword = false; GoTo(TutorialStep.CreateAccount); break;
            case (TutorialStep.CreateAccount, TutorialEvent.WeakPasswordRejected): _weakPassword = true; GoTo(TutorialStep.CreateAccount); break;
            case (TutorialStep.CreateAccount, TutorialEvent.CreateAccountCancelled): GoTo(TutorialStep.OpenCreateAccount); break;
            case (TutorialStep.CreateAccount, TutorialEvent.AccountCreated): GoTo(TutorialStep.LogIn); break;
            case (TutorialStep.LogIn, TutorialEvent.LoggedIn): break;
            case (TutorialStep.LogIn, TutorialEvent.LoginPhishingDomainShown): GoTo(TutorialStep.LoginPhishingPrompt); break;
            case (TutorialStep.LogIn, TutorialEvent.LoginPhishingCompleted): GoTo(TutorialStep.OpenEmails); break;
            case (TutorialStep.LoginPhishingPrompt, TutorialEvent.LoginPhishingCompleted): GoTo(TutorialStep.OpenEmails); break;
            case (TutorialStep.OpenEmails, TutorialEvent.EmailsOpened): GoTo(TutorialStep.OpenObjectiveMail); break;
            case (TutorialStep.OpenObjectiveMail, TutorialEvent.ObjectivesMailOpened): GoTo(TutorialStep.CopyObjectives); break;
            case (TutorialStep.CopyObjectives, TutorialEvent.ObjectivesCopied): GoTo(TutorialStep.OpenTickets); break;
            case (TutorialStep.OpenTickets, TutorialEvent.TicketsOpened): GoTo(TutorialStep.OpenTicket); break;
            case (TutorialStep.OpenTicket, TutorialEvent.TicketOpened): GoTo(TutorialStep.AnswerTicket); break;
            case (TutorialStep.AnswerTicket, TutorialEvent.TicketAnswered): GoTo(TutorialStep.OpenOrders); break;
            case (TutorialStep.OpenOrders, TutorialEvent.OrdersOpened): GoTo(TutorialStep.OpenInventory); break;
            case (TutorialStep.OpenInventory, TutorialEvent.InventoryOpened): GoTo(TutorialStep.OpenReports); break;
            case (TutorialStep.OpenReports, TutorialEvent.ReportsOpened): GoTo(TutorialStep.AwaitObjectives); break;
            case (TutorialStep.AwaitObjectives, TutorialEvent.AllObjectivesComplete): GoTo(TutorialStep.PostLogoutQuestion); break;
        }
    }

    private void Next()
    {
        switch (_step)
        {
            case TutorialStep.Intro: GoTo(TutorialStep.DesktopSilence); break;
            case TutorialStep.DesktopSilence: GoTo(TutorialStep.WorkflowIntro); break;
            case TutorialStep.WorkflowIntro: GoTo(TutorialStep.TurnOnComputer); break;
            case TutorialStep.UpdateClosedOk: GoTo(TutorialStep.UpdateWarning); break;
            case TutorialStep.UpdateWarning: GoTo(TutorialStep.OpenCreateAccount); break;
            case TutorialStep.UpdateApology: GoTo(TutorialStep.OpenCreateAccount); break;
            case TutorialStep.PostLogoutQuestion: GoTo(TutorialStep.TutorialComplete); break;
            case TutorialStep.TutorialComplete: GoTo(TutorialStep.Done); break;
        }
    }

    private void GoTo(TutorialStep step)
    {
        _step = step;
        bool dialogue = true, choices = false, next = false;
        string text = "", hint = "";
        IReadOnlyList<string> targets = NoTargets;
        switch (step)
        {
            case TutorialStep.Intro: text = WorkstationLine; break;
            case TutorialStep.DesktopSilence: text = "…"; break;
            case TutorialStep.WorkflowIntro: text = "Ahem. Since this is your first time, let me walk you through your workflow."; break;
            case TutorialStep.TurnOnComputer: text = "Open the browser."; targets = new[] { TutorialIds.DesktopIngatIcon }; break;
            case TutorialStep.UpdateChallenge: dialogue = false; targets = new[] { TutorialIds.UpdatePrompt, TutorialIds.UpdateSite }; break;
            case TutorialStep.UpdateClosedOk: text = UpdateClosedLine; next = true; break;
            case TutorialStep.UpdateWarning: text = UpdateWarningLine; next = true; break;
            case TutorialStep.UpdateLeaveSite: text = UpdateDownloadLine; hint = "Go back to INGAT."; targets = new[] { TutorialIds.UpdateSiteReturn }; break;
            case TutorialStep.UpdateApology: text = "Sorry, won't happen again."; next = true; break;
            case TutorialStep.OpenCreateAccount: text = CreateAccountLine; hint = "Create your admin account."; targets = new[] { TutorialIds.LoginCreateButton }; break;
            case TutorialStep.CreateAccount: text = _weakPassword ? WeakPasswordLine : CreateAccountLine; hint = "Fill in the form and create the account."; targets = new[] { TutorialIds.CreateForm }; break;
            case TutorialStep.LogIn: text = "Log in with the credentials you just created."; hint = "If the address looks suspicious, focus the address bar and press Tab."; targets = new[] { TutorialIds.LoginForm }; break;
            case TutorialStep.LoginPhishingPrompt: text = "Hold it! The link looks suspicious. Hmm… click the address bar, then press Tab. Perfect! Watch out for these phishing domains, you hear? We've been receiving an uptick in cyber attacks, after all."; targets = new[] { TutorialIds.LoginAddressBar }; break;
            case TutorialStep.OpenEmails: text = "Click the Emails tab at the top; I'll send your daily objectives there."; targets = new[] { TutorialIds.BrowserEmails }; break;
            case TutorialStep.OpenObjectiveMail: text = "Open the daily objectives email."; targets = new[] { TutorialIds.ObjectiveMail }; break;
            case TutorialStep.CopyObjectives: text = "Copy the objectives to the note at the corner of your screen using the copy button."; targets = new[] { TutorialIds.CopyObjectives }; break;
            case TutorialStep.OpenTickets: text = "Perfect! Start by checking the tickets raised by our employees."; targets = new[] { TutorialIds.NavTickets }; break;
            case TutorialStep.OpenTicket: text = TicketLine; targets = new[] { TutorialIds.FirstTicket }; break;
            case TutorialStep.AnswerTicket: text = "Answer the employee's question in the ticket."; targets = new[] { TutorialIds.FirstTicket }; break;
            case TutorialStep.OpenOrders: text = "Orders need to be checked against inventory. Accept a matching request; flag and deny one that doesn't match."; targets = new[] { TutorialIds.NavOrders }; break;
            case TutorialStep.OpenInventory: text = "These are today's inventory logs. Review them when checking orders."; targets = new[] { TutorialIds.NavInventory }; break;
            case TutorialStep.OpenReports: text = "After completing the other objectives, generate the daily report, end your shift, then log out."; targets = new[] { TutorialIds.NavReports }; break;
            case TutorialStep.AwaitObjectives: dialogue = false; break;
            case TutorialStep.PostLogoutQuestion: text = "Oh…? Done already?"; choices = true; break;
            case TutorialStep.TutorialComplete: text = "Good work! Now that you're familiar with the workflow, I'll leave everything in your capable hands."; next = true; break;
            default: dialogue = false; break;
        }
        Text = text; Hint = hint; Targets = targets; ShowDialogue = dialogue; ShowChoices = choices; ShowNext = next;
        OnPropertyChanged(nameof(Step)); OnPropertyChanged(nameof(Speaker)); OnPropertyChanged(nameof(TapToContinue)); OnPropertyChanged(nameof(IsActive)); OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(ConcealFirstTicket)); StepChanged?.Invoke();
    }
}
