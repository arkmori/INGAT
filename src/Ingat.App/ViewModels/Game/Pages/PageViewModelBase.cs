using Ingat.App.ViewModels.Browser;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>Base for the bare-bones pages shown in the main screen.</summary>
public abstract class PageViewModelBase : ViewModelBase, IRefreshable
{
    protected PageViewModelBase(string title)
    {
        Title = title;
    }

    public string Title { get; }
    public string Placeholder => "This page is empty for now.";

    // Override in a page to reset what the player did on it. The bare pages have nothing to reset.
    public virtual void Refresh() { }
}