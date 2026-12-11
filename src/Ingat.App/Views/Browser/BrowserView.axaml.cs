using Avalonia.Controls;

using Avalonia.Input;
using Ingat.App.ViewModels.Browser;

namespace Ingat.App.Views.Browser;

public partial class BrowserView : UserControl
{
    public BrowserView() => InitializeComponent();

    private async void AddressBar_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Tab || DataContext is not BrowserViewModel browser ||
            !browser.IsLoginPhishingDomainEventActive)
            return;

        e.Handled = true;
        await browser.CompleteLoginPhishingDomainEventAsync();
    }
}
