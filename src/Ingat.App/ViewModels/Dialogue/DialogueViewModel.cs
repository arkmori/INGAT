using System.Windows.Input;
using Ingat.App.Services;

namespace Ingat.App.ViewModels.Dialogue;

/// <summary>
/// The opening scene with Mane-san (storyboard: "Hey, you! Janitor!"). Walks through the lines one by one,
/// asks for the player's name and raises <see cref="Finished"/> when the scene is over or skipped.
/// </summary>
public sealed class DialogueViewModel : ViewModelBase
{
    private const string ManeSan = "Mane-san";
    private const string Player = "Player";
    private const string NamePlaceholder = "{name}";

    // A step is either a spoken line or the "type your name" prompt (which keeps showing the question above it)
    private sealed record Step(string Speaker, string Text, bool AsksName = false);

    private static readonly Step[] Script =
    {
        new(ManeSan, "Hey, you! Janitor!"),
        new(Player, "Yes…?"),
        new(ManeSan, "What's your name?"),
        new(ManeSan, "What's your name?", AsksName: true),
        new(ManeSan, "Brilliant. How does " + NamePlaceholder + ", head of the IT department, sound to you?"),
        new(Player, "…?"),
        new(ManeSan, "You're in luck! That's you now!"),
    };

    private readonly PlayerSession _session;
    private int _index;
    private bool _nameChosen;
    private bool _finished;
    private string _speaker = ManeSan;
    private string _text = "";
    private bool _isNameInput;
    private string _nameInput = "";

    public DialogueViewModel(PlayerSession session)
    {
        _session = session;
        AdvanceCommand = new RelayCommand(Advance);
        ConfirmNameCommand = new RelayCommand(ConfirmName);
        SkipCommand = new RelayCommand(Skip);
        ShowStep();
    }

    /// <summary>Raised once, when the last line was read or the scene was skipped.</summary>
    public event Action? Finished;

    public string Speaker { get => _speaker; private set => SetProperty(ref _speaker, value); }
    public string Text { get => _text; private set => SetProperty(ref _text, value); }
    public bool IsNameInput { get => _isNameInput; private set => SetProperty(ref _isNameInput, value); }
    public string NameInput { get => _nameInput; set => SetProperty(ref _nameInput, value); }
    public int MaxNameLength => PlayerSession.MaxNameLength;

    public ICommand AdvanceCommand { get; }
    public ICommand ConfirmNameCommand { get; }
    public ICommand SkipCommand { get; }

    /// <summary>Starts the scene from the first line.</summary>
    public void Begin()
    {
        _index = 0;
        _finished = false;
        _nameChosen = false;
        NameInput = "";
        ShowStep();
    }

    /// <summary>Next line. Does nothing while the name is being typed (use ConfirmName for that).</summary>
    public void Advance()
    {
        if (_finished || IsNameInput) return;

        if (_index >= Script.Length - 1)
        {
            Finish();
            return;
        }

        _index++;
        ShowStep();
    }

    /// <summary>Takes the typed name (blank becomes Player 007) and moves on.</summary>
    public void ConfirmName()
    {
        if (_finished || !IsNameInput) return;

        _session.Name = NameInput; // the session turns a blank name into the default one
        _nameChosen = true;
        _index++;
        ShowStep();
    }

    /// <summary>Skips the rest of the scene. A name that was not chosen yet becomes Player 007.</summary>
    public void Skip()
    {
        if (_finished) return;
        if (!_nameChosen) _session.Name = PlayerSession.DefaultName;
        Finish();
    }

    private void ShowStep()
    {
        var step = Script[_index];
        Speaker = step.Speaker;
        Text = step.Text.Replace(NamePlaceholder, _session.Name);
        IsNameInput = step.AsksName;
    }

    private void Finish()
    {
        _finished = true;
        IsNameInput = false;
        Finished?.Invoke();
    }
}
