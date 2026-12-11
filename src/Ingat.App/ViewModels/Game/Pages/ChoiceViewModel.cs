using System.Windows.Input;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>A button with a label: a ticket answer, or a button on the fake download site.</summary>
public sealed class ChoiceViewModel
{
    public ChoiceViewModel(string text, ICommand command)
    {
        Text = text;
        Command = command;
    }

    public string Text { get; }
    public ICommand Command { get; }
}
