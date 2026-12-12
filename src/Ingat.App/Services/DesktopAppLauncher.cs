using Ingat.App.ViewModels;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.ViewModels.Game;
using Ingat.App.ViewModels.Tutorial;
using Ingat.App.ViewModels.Windows;
using Ingat.Application.Services;

namespace Ingat.App.Services;

/// <summary>Knows what each desktop icon opens. Keeps that logic out of Views and the main ViewModel.</summary>
public sealed class DesktopAppLauncher : IShiftReportPresenter
{
    private const string Suffix = " - INGAT";
    private const string BrowserKey = "play";
    private bool _hasShownBrowserUpdatePrompt;
    private BrowserViewModel? _browser;

    private readonly WindowManagerService _windows;
    private readonly NoteService _note;
    private readonly AccountService _accounts;
    private readonly LogisticsRunService _logistics;
    private readonly MailboxService _mailbox;
    private readonly AudioSettings _audio;
    private readonly DisplaySettings _display;
    private readonly ShiftObjectivesService? _objectives;
    private readonly TicketService? _tickets;
    private readonly ThreatLog? _threats;
    private readonly ISoundEffects? _sfx;
    private readonly IShiftCompletePresenter? _shiftScreen;
    private readonly ITutorialEvents _tutorial;
    private readonly RunHistoryService? _runHistory;
    private readonly RunProgressStore? _progress;

    public DesktopAppLauncher(
        WindowManagerService windows,
        NoteService note,
        AccountService accounts,
        LogisticsRunService logistics,
        MailboxService mailbox,
        AudioSettings? audio = null,
        DisplaySettings? display = null,
        ShiftObjectivesService? objectives = null,
        TicketService? tickets = null,
        ThreatLog? threats = null,
        ISoundEffects? sfx = null,
        IShiftCompletePresenter? shiftScreen = null,
        ITutorialEvents? tutorial = null,
        RunHistoryService? runHistory = null,
        RunProgressStore? progress = null)
    {
        _tutorial = tutorial ?? NullTutorialEvents.Instance;
        _runHistory = runHistory;
        _progress = progress;
        _objectives = objectives;
        _tickets = tickets;
        _threats = threats;
        _sfx = sfx;
        _shiftScreen = shiftScreen;
        _audio = audio ?? new AudioSettings();
        _display = display ?? new DisplaySettings();
        _logistics = logistics;
        _mailbox = mailbox;
        _windows = windows;
        _note = note;
        _accounts = accounts;
    }

    public void Launch(DesktopApp app)
    {
        var def = DesktopApps.Get(app);
        switch (app)
        {
            case DesktopApp.Play:
                OpenBrowser(def);
                break;

            case DesktopApp.Settings:
                _windows.Open(
                    "settings",
                    "Settings" + Suffix,
                    def.IconUri,
                    new SettingsViewModel(_audio, _display),
                    640,
                    420,
                    canResize: false);
                break;

            case DesktopApp.RunHistory:
                var historyWindow = _windows.Windows.FirstOrDefault(w => w.Key == "history");
                if (historyWindow is not null)
                {
                    if (historyWindow.Content is RunHistoryViewModel historyViewModel) historyViewModel.Refresh();
                    _windows.Activate(historyWindow);
                    break;
                }
                _windows.Open(
                    "history",
                    "History" + Suffix,
                    def.IconUri,
                    new RunHistoryViewModel(_runHistory),
                    760,
                    520);
                break;

            case DesktopApp.HowToPlay:
                _windows.Open(
                    "howto",
                    "How to play" + Suffix,
                    def.IconUri,
                    new TextWindowViewModel("How to play", AppInfoText.HowToPlay),
                    600,
                    420);
                break;

        }
    }

    private const string ShiftReportKey = "shift-report";

    /// <summary>A shift (or the tutorial) ended: the "Shift Report" window pops out.</summary>
    public void Show(ShiftReportViewModel report)
    {
        Close();
        var window = _windows.Open(
            ShiftReportKey,
            "INGAT \u2014 Shift Report",
            DesktopApps.Get(DesktopApp.Play).IconUri,
            report,
            1000,
            700,
            canMinimize: false);

        report.Close = () => _windows.Close(window);
    }

    private const string TutorialCompleteKey = "tutorial-complete";

    /// <summary>The tutorial is done: the "Setup Wizard" window pops out.</summary>
    public void Show(TutorialCompleteViewModel tutorial)
    {
        Close();
        var window = _windows.Open(
            TutorialCompleteKey,
            "INGAT Setup Wizard",
            DesktopApps.Get(DesktopApp.Play).IconUri,
            tutorial,
            1000,
            700,
            canMinimize: false);

        tutorial.Close = () => _windows.Close(window);
    }

    public void Close()
    {
        foreach (var key in new[] { ShiftReportKey, TutorialCompleteKey })
        {
            var existing = _windows.Windows.FirstOrDefault(w => w.Key == key);
            if (existing is not null) _windows.Close(existing);
        }
    }

    public void ShowMessage(string title, string message)
    {
        var box = new MessageBoxViewModel(message);
        var window = _windows.Open(
            "msg-" + Guid.NewGuid(),
            title,
            box.IconUri,
            box,
            400,
            170,
            canMinimize: false,
            canResize: false);

        box.Close = () => _windows.Close(window);
    }

    // The browser hosts the INGAT game page and the mail page as tabs.
    private void OpenBrowser(DesktopAppDefinition def)
    {
        var existing = _windows.Windows.FirstOrDefault(w => w.Key == BrowserKey);
        if (existing is not null)
        {
            _windows.Activate(existing);
            return;
        }

        if (_browser is null)
        {
            bool showUpdatePrompt = !_hasShownBrowserUpdatePrompt;
            _hasShownBrowserUpdatePrompt = true;
            _browser = new BrowserViewModel(
                new GameViewModel(_accounts, _logistics, _objectives, _tickets, _threats, _sfx, _shiftScreen, this, _tutorial, _runHistory, _progress),
                new EmailViewModel(_note, _mailbox, _objectives, _sfx, _tutorial),
                showUpdatePrompt,
                _tutorial);
            _tutorial.Report(TutorialEvent.BrowserOpened);
        }

        _windows.Open(BrowserKey, "INGAT", def.IconUri, _browser, 1000, 660, disposeContentOnClose: false);
    }

    public void ResetBrowserSession()
    {
        _browser?.Dispose();
        _browser = null;
        _hasShownBrowserUpdatePrompt = false;
    }
}
