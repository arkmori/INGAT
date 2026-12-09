namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>Base for the bare-bones pages shown in the main screen.</summary>
public abstract class PageViewModelBase : ViewModelBase
{
    protected PageViewModelBase(string title)
    {
        Title = title;
    }

    public string Title { get; }
    public string Placeholder => "This page is empty for now.";
}