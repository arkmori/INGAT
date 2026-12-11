namespace Ingat.App.Services;

/// <summary>The Help and About texts, written once and shown in Settings (and in the How to play window).</summary>
public static class AppInfoText
{
    public static IReadOnlyList<string> HowToPlay { get; } = new[]
    {
        "1. Start a new run and follow Mane-san's short tutorial.",
        "2. Create a fictional practice username and password, then recall the password to confirm it.",
        "3. Work through five shifts. In each one, inspect the message, link, page or file, then choose how to respond.",
        "4. Best choices earn 2 points, Acceptable earns 1, Unsafe earns 0. Acceptable and Unsafe choices show a correction, and the timer pauses while you read it.",
        "5. After each shift you see your accuracy, decision quality, time and stars. Finished runs are kept in Run History and can be exported to CSV.",
        "Tip: F11 switches between full screen and a window.",
    };

    public static IReadOnlyList<string> About { get; } = new[]
    {
        "INGAT: a cybersecurity awareness simulation game. Standalone Windows desktop prototype for ITSD81.",
        "Prototype 0.1 (Phase 1: retro desktop shell and browser).",
        "Built with C#, .NET 8, Avalonia UI, MVVM, Entity Framework Core and SQLite.",
        "Mouse cursors: Jeelh Retro Cursors.",
        "Music: osynthw (retro chill screen) and bombinsound (retro funky groove lightweight funk).",
        "Sound effects: from khinsider.",
    };
}
