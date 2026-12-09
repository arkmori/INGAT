namespace Ingat.App.ViewModels.Browser;

public enum PageNavigationKind
{
    // The page moved to a new screen, so Back can return to the old one
    Forward,

    // The page cleared its own history (for example after login or logout)
    Reset
}

/// <summary>A browser tab's content that has its own screens and can go back through them.</summary>
public interface IBrowserPage : IRefreshable
{
    event Action<PageNavigationKind>? Navigated;

    // Returns to the previous screen without raising Navigated
    void GoBack();
}