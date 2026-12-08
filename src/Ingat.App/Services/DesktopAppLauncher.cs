using Ingat.App.ViewModels;
using Ingat.App.ViewModels.Browser;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.ViewModels.Onboarding;
using Ingat.App.ViewModels.Windows;

namespace Ingat.App.Services;

/// <summary>Knows what each desktop icon opens. Keeps that logic out of Views and the main ViewModel.</summary>
public sealed class DesktopAppLauncher
{
    private const string Suffix = " - I.N.G.A.T.";
    private const string BrowserKey = "play";

    private readonly WindowManagerService _windows;
    private readonly NoteService _note;

    public DesktopAppLauncher(WindowManagerService windows, NoteService note)
    {
        _windows = windows;
        _note = note;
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
                _windows.Open("settings", "Settings" + Suffix, def.IconUri, new TextWindowViewModel("Settings", new[]
                {
                    "No options are available yet."
                }), 480, 260, canResize: false);
                break;

            case DesktopApp.RunHistory:
                _windows.Open("history", "History" + Suffix, def.IconUri, new TextWindowViewModel("Run History", new[]
                {
                    "No runs are recorded yet.",
                    "Once the simulation engine is built, every completed run will be listed here with its shift scores, " +
                    "password recall result and each decision. You will be able to export them to CSV from this window."
                }), 560, 320);
                break;

            case DesktopApp.HowToPlay:
                _windows.Open("howto", "How to play" + Suffix, def.IconUri, new TextWindowViewModel("How to play", new[]
                {
                    "1. Start a new run and follow Mane-san's short tutorial.",
                    "2. Create a fictional practice username and password, then recall the password to confirm it.",
                    "3. Work through five shifts. In each one, inspect the message, link, page or file, then choose how to respond.",
                    "4. Best choices earn 2 points, Acceptable earns 1, Unsafe earns 0. Acceptable and Unsafe choices show a correction, and the timer pauses while you read it.",
                    "5. After each shift you see your accuracy, decision quality, time and stars. Finished runs are kept in Run History and can be exported to CSV."
                }), 600, 420);
                break;

            case DesktopApp.About:
                _windows.Open("about", "About" + Suffix, def.IconUri, new TextWindowViewModel("About I.N.G.A.T.", new[]
                {
                    "Cybersecurity awareness simulation game. Standalone Windows desktop prototype for ITSD81.",
                    "Prototype 0.1 (Phase 1: retro desktop shell and browser).",
                    "Built with C#, .NET 8, Avalonia UI, MVVM, Entity Framework Core and SQLite.",
                    "Mouse cursors: Jeelh Retro Cursors."
                }), 480, 320, canResize: false);
                break;
        }
    }

    public void ShowMessage(string title, string message)
    {
        var box = new MessageBoxViewModel(message);
        var window = _windows.Open("msg-" + Guid.NewGuid(), title, box.IconUri, box, 400, 170,
            canMinimize: false, canResize: false);
        box.Close = () => _windows.Close(window);
    }

    // The browser hosts the INGAT system page and the mail page as tabs
    private void OpenBrowser(DesktopAppDefinition def)
    {
        var existing = _windows.Windows.FirstOrDefault(w => w.Key == BrowserKey);
        if (existing is not null)
        {
            _windows.Activate(existing);
            return;
        }

        var welcome = new WelcomeViewModel(
            new RelayCommand(StartNewRun),
            new RelayCommand(() => Launch(DesktopApp.RunHistory)),
            new RelayCommand(() => Launch(DesktopApp.HowToPlay)));
        var browser = new BrowserViewModel(welcome, new EmailViewModel(_note));

        _windows.Open(BrowserKey, "Browser" + Suffix, def.IconUri, browser, 880, 600);
    }

    private void StartNewRun() =>
        ShowMessage("I.N.G.A.T.",
            "The simulation engine (tutorial, shifts, scoring) is built in the next phases. This button will start a new run.");
}