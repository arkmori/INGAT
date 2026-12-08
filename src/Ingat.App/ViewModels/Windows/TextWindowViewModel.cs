namespace Ingat.App.ViewModels.Windows;

/// <summary>A simple heading + paragraphs window (Read me, How to play, About, Run History).</summary>
public sealed class TextWindowViewModel : ViewModelBase
{
    public TextWindowViewModel(string heading, IReadOnlyList<string> paragraphs)
    {
        Heading = heading;
        Paragraphs = paragraphs;
    }

    public string Heading { get; }
    public IReadOnlyList<string> Paragraphs { get; }
}
