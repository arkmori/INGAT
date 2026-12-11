using Ingat.App.ViewModels;

namespace Ingat.App.Services;

/// <summary>The "Note to self" sticky note shared by the desktop and the browser.</summary>
public sealed class NoteService : ViewModelBase
{
    public const string DefaultText =
        "Double-click an icon to open it. Drag icons to rearrange them. Esc closes the active window. Everything in here is fictional.";

    private string _text = DefaultText;
    private bool _isVisible = true;
    private bool _hasObjectives;

    public string Text { get => _text; private set => SetProperty(ref _text, value); }
    public bool IsVisible { get => _isVisible; private set => SetProperty(ref _isVisible, value); }

    public void Dismiss() => IsVisible = false;

    // Replaces the note with the given objective lines and shows it again
    public void SetObjectives(IReadOnlyList<string> lines)
    {
        _hasObjectives = true;
        UpdateObjectives(lines);
        IsVisible = true;
    }

    public void UpdateObjectives(IReadOnlyList<string> lines)
    {
        if (!_hasObjectives) return;
        Text = "Today's objectives:\n" + string.Join("\n", lines);
    }
}
