using System.Windows.Input;

namespace Ingat.App.ViewModels.Tutorial;

public enum TutorialStep
{
    Off,
    Intro,           // Mane-san introduces the workstation, the player picks a reply
    TurnOnComputer,  // open INGAT from the desktop
    OpenCreateAccount,
    CreateAccount,
    LogIn,
    OpenTickets,
    UpdateChallenge, // the fake "update your browser" prompt: the player decides, nobody guides them
    UpdateClosedOk,  // closed the prompt / left the site without downloading: Mane-san compliments
    UpdateLeaveSite, // clicked a download: Mane-san cancels it, the player must go back
    OpenTicket,
    AnswerTicket,
    Done,
}

public sealed record TutorialChoice(string Text, ICommand Command);

/// <summary>
/// The tutorial after the opening scene (storyboard: "In the IT department office workstation" up to the first
/// multiple-choice ticket). One step at a time: a step only ends when the player does the thing it asks for.
/// Pure logic; the spotlight and the dialogue box are drawn by TutorialView.
/// </summary>
public sealed class TutorialViewModel : ViewModelBase, ITutorialEvents
{
    public const string ManeSan = "Mane-san";

    // ---- Storyboard lines ----
    public const string WorkstationLine = "This is your new workstation and office! Here, you will perform daily tasks.";
    public const string ChoiceA = "I don't have a say in this, do I?";
    public const string ChoiceB = "Great, what do I do first?";
    public const string ReplyA = "Nope! Now turn on the computer.";
    public const string ReplyB = "Turn on the computer.";
    public const string CreateAccountLine =
        "Since this is your first time working, create an admin account first. Make sure to use a unique password. " +
        "DO NOT forget your password; you'll use it many, many times.";
    public const string WeakPasswordLine =
        "Choose a stronger password. It should be at least eight characters long and include uppercase letters, numbers, and unique characters.";
    public const string TicketsLine = "Perfect! First, check the system for tickets raised by our employees.";
    public const string UpdateClosedLine = "It's good you didn't download any updates. Our system is on the latest version.";
    public const string UpdateDownloadLine = "Cancel that. There's no need to update.";
    public const string TicketLine = "Oh, look, there's a request ticket. Click the ticket to see what it's all about.";

    // ---- Not in the storyboard: short placeholder so the box is not left on an outdated line ----
    public const string AnswerLine = "Take your time and pick the answer you think is safest.";

    private static readonly IReadOnlyList<string> NoTargets = Array.Empty<string>();

    private TutorialStep _step = TutorialStep.Off;
    private bool _pickedDenial;   // chose "I don't have a say in this, do I?"
    private bool _weakPassword;   // the last create-account try had a weak password
    private string _text = "";
    private string _hint = "";
    private IReadOnlyList<string> _targets = NoTargets;
    private bool _showDialogue;
    private bool _showChoices;
    private bool _showNext;

    public TutorialViewModel()
    {
        Choices = new[]
        {
            new TutorialChoice(ChoiceA, new RelayCommand(() => Choose(true))),
            new TutorialChoice(ChoiceB, new RelayCommand(() => Choose(false))),
        };
        NextCommand = new RelayCommand(Next);
        SkipCommand = new RelayCommand(Skip);
    }

    public event Action? StepChanged;

    public TutorialStep Step => _step;
    public bool IsActive => _step is not (TutorialStep.Off or TutorialStep.Done);
    public bool IsFinished => _step == TutorialStep.Done;
    public string Speaker => ManeSan;
    public string Text { get => _text; private set => SetProperty(ref _text, value); }
    public string Hint { get => _hint; private set { if (SetProperty(ref _hint, value)) OnPropertyChanged(nameof(HasHint)); } }
    public bool HasHint => _hint.Length > 0;

    /// <summary>Ids of the controls that stay bright and clickable. Empty = everything is shadowed.</summary>
    public IReadOnlyList<string> Targets { get => _targets; private set => SetProperty(ref _targets, value); }

    public bool ShowDialogue { get => _showDialogue; private set => SetProperty(ref _showDialogue, value); }
    public bool ShowChoices { get => _showChoices; private set => SetProperty(ref _showChoices, value); }
    public bool ShowNext { get => _showNext; private set => SetProperty(ref _showNext, value); }

    public IReadOnlyList<TutorialChoice> Choices { get; }
    public ICommand NextCommand { get; }
    public ICommand SkipCommand { get; }

    public bool ConcealFirstTicket => _step == TutorialStep.OpenTicket;

    /// <summary>Starts from the first line (called when the opening scene is over).</summary>
    public void Begin()
    {
        _pickedDenial = false;
        _weakPassword = false;
        GoTo(TutorialStep.Intro);
    }

    /// <summary>Stops the tutorial and puts the screen back to normal (power off, or skipped).</summary>
    public void Skip()
    {
        if (!IsActive) return;
        GoTo(TutorialStep.Done);
    }

    /// <summary>Back to "not started" (the title screen shows again).</summary>
    public void Reset()
    {
        if (_step == TutorialStep.Off) return;
        GoTo(TutorialStep.Off);
    }

    public void Report(TutorialEvent e)
    {
        switch (_step, e)
        {
            case (TutorialStep.TurnOnComputer, TutorialEvent.BrowserOpened):
                GoTo(TutorialStep.OpenCreateAccount);
                break;

            case (TutorialStep.OpenCreateAccount, TutorialEvent.CreateAccountScreenShown):
            case (TutorialStep.LogIn, TutorialEvent.CreateAccountScreenShown):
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
                GoTo(TutorialStep.LogIn);
                break;

            case (TutorialStep.LogIn, TutorialEvent.LoggedIn):
                GoTo(TutorialStep.OpenTickets);
                break;

            // The browser reports the prompt before the sidebar click is reported, so a prompt wins over "tickets opened"
            case (TutorialStep.OpenTickets, TutorialEvent.UpdatePromptShown):
                GoTo(TutorialStep.UpdateChallenge);
                break;
            case (TutorialStep.OpenTickets, TutorialEvent.TicketsOpened):
                GoTo(TutorialStep.OpenTicket);
                break;

            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdatePromptDismissed):
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdateSiteClosed):
                GoTo(TutorialStep.UpdateClosedOk);
                break;
            case (TutorialStep.UpdateChallenge, TutorialEvent.UpdateDownloadClicked):
                GoTo(TutorialStep.UpdateLeaveSite);
                break;

            case (TutorialStep.UpdateLeaveSite, TutorialEvent.UpdateSiteClosed):
                GoTo(TutorialStep.OpenTicket);
                break;

            case (TutorialStep.OpenTicket, TutorialEvent.TicketOpened):
                GoTo(TutorialStep.AnswerTicket);
                break;

            case (TutorialStep.AnswerTicket, TutorialEvent.TicketAnswered):
                GoTo(TutorialStep.Done);
                break;
        }
    }

    private void Choose(bool denial)
    {
        if (_step != TutorialStep.Intro) return;
        _pickedDenial = denial;
        GoTo(TutorialStep.TurnOnComputer);
    }

    // "Next" is only offered on a line that asks the player to do nothing else
    private void Next()
    {
        if (_step == TutorialStep.UpdateClosedOk) GoTo(TutorialStep.OpenTicket);
    }

    private void GoTo(TutorialStep step)
    {
        _step = step;

        bool dialogue = true, choices = false, next = false;
        string text = "", hint = "";
        IReadOnlyList<string> targets = NoTargets;

        switch (step)
        {
            case TutorialStep.Intro:
                text = WorkstationLine;
                hint = "Choose a reply.";
                choices = true;
                break;

            case TutorialStep.TurnOnComputer:
                text = _pickedDenial ? ReplyA : ReplyB;
                hint = "Double-click the INGAT icon on the desktop.";
                targets = new[] { TutorialIds.DesktopIngatIcon };
                break;

            case TutorialStep.OpenCreateAccount:
                text = CreateAccountLine;
                hint = "Click \"Create account\".";
                targets = new[] { TutorialIds.LoginCreateButton };
                break;

            case TutorialStep.CreateAccount:
                text = _weakPassword ? WeakPasswordLine : CreateAccountLine;
                hint = "Fill in the form, then click \"Create account\".";
                targets = new[] { TutorialIds.CreateForm };
                break;

            case TutorialStep.LogIn:
                text = TicketsLine;
                hint = "Log in with the account you just made.";
                targets = new[] { TutorialIds.LoginForm };
                break;

            case TutorialStep.OpenTickets:
                text = TicketsLine;
                hint = "Click \"Tickets\" in the sidebar.";
                targets = new[] { TutorialIds.NavTickets };
                break;

            case TutorialStep.UpdateChallenge:
                dialogue = false; // a test: Mane-san stays quiet until the player has decided
                targets = new[] { TutorialIds.UpdatePrompt, TutorialIds.UpdateSite };
                break;

            case TutorialStep.UpdateClosedOk:
                text = UpdateClosedLine;
                next = true;
                break;

            case TutorialStep.UpdateLeaveSite:
                text = UpdateDownloadLine;
                hint = "Click \"Return to INGAT\".";
                targets = new[] { TutorialIds.UpdateSiteReturn };
                break;

            case TutorialStep.OpenTicket:
                text = TicketLine;
                hint = "Click the ticket.";
                targets = new[] { TutorialIds.FirstTicket };
                break;

            case TutorialStep.AnswerTicket:
                text = AnswerLine;
                hint = "Pick an answer.";
                targets = new[] { TutorialIds.FirstTicket };
                break;

            default: // Off, Done
                dialogue = false;
                break;
        }

        Text = text;
        Hint = hint;
        Targets = targets;
        ShowDialogue = dialogue;
        ShowChoices = choices;
        ShowNext = next;
        OnPropertyChanged(nameof(Step));
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(ConcealFirstTicket));
        StepChanged?.Invoke();
    }
}
