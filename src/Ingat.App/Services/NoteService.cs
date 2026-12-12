using Ingat.App.ViewModels;

namespace Ingat.App.Services;

public sealed record NoteObjectiveLine(string Text, bool IsComplete);

/// <summary>The "Note to self" sticky note shared by the desktop and the browser.</summary>
public sealed class NoteService : ViewModelBase
{
    public const string DefaultText =
        "Double-click an icon to open it. Drag icons to rearrange them. Esc closes the active window. Everything in here is fictional.";

    private string _text = DefaultText;
    private bool _isVisible = true;
    private bool _hasObjectives;
    private IReadOnlyList<NoteObjectiveLine> _objectiveLines = Array.Empty<NoteObjectiveLine>();

    public string Text { get => _text; private set => SetProperty(ref _text, value); }
    public bool IsVisible { get => _isVisible; private set => SetProperty(ref _isVisible, value); }
    public bool HasObjectives => _hasObjectives;
    public IReadOnlyList<NoteObjectiveLine> ObjectiveLines => _objectiveLines;

    public void Dismiss() => IsVisible = false;

    // Replaces the note with the given objective lines and shows it again
    public void SetObjectives(IReadOnlyList<string> lines)
    {
        if (!_hasObjectives)
        {
            _hasObjectives = true;
            OnPropertyChanged(nameof(HasObjectives));
        }
        UpdateObjectives(lines);
        IsVisible = true;
    }

    public void UpdateObjectives(IReadOnlyList<string> lines)
    {
        if (!_hasObjectives) return;
        _objectiveLines = lines.Select(line =>
        {
            bool complete = line.StartsWith("[x]", StringComparison.OrdinalIgnoreCase);
            string text = line.Length >= 3 && line[0] == '[' && line[2] == ']'
                ? line[3..].TrimStart()
                : line;
            return new NoteObjectiveLine(text, complete);
        }).ToList();
        OnPropertyChanged(nameof(ObjectiveLines));
        Text = "Today's objectives:\n" + string.Join("\n", lines);
    }
}
