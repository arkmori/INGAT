using System.Windows.Input;

namespace Ingat.App.ViewModels.Onboarding;

/// <summary>The INGAT start screen shown inside a desktop window.</summary>
public sealed class WelcomeViewModel : ViewModelBase
{
    public WelcomeViewModel(ICommand startCommand, ICommand historyCommand, ICommand manualCommand)
    {
        StartCommand = startCommand;
        HistoryCommand = historyCommand;
        ManualCommand = manualCommand;
    }

    public string Heading => "I.N.G.A.T.";

    public string Tagline =>
        "A cybersecurity awareness simulation. Practice spotting digital threats and making safe choices. " +
        "Everything here is fictional.";

    public IReadOnlyList<InfoCard> Cards { get; } = new[]
    {
        new InfoCard("Shift 1: Phishing Messages", "Read the sender, the wording and the hook before you trust a message."),
        new InfoCard("Shift 2: Links & Fake Websites", "Check the address first. Decide whether a link or login page is safe."),
        new InfoCard("Shift 3: Mixed Inbox Sorting", "Sort a mixed inbox: what is real, what is a trap, what needs a second look."),
        new InfoCard("Shift 4: Accounts, Passwords & Privacy", "Make a practice account and recall your password. It never leaves memory."),
        new InfoCard("Shift 5: Mixed Threats & Attachments", "Everything at once, including files that should never be opened."),
        new InfoCard("How you are scored", "Best = 2, Acceptable = 1, Unsafe = 0. Mistakes show a fix and the clock pauses."),
    };

    public ICommand StartCommand { get; }
    public ICommand HistoryCommand { get; }
    public ICommand ManualCommand { get; }
}
