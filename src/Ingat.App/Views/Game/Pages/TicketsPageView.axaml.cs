using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Ingat.App.ViewModels.Game.Pages;

namespace Ingat.App.Views.Game.Pages;

public partial class TicketsPageView : UserControl
{
    public TicketsPageView()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, OnPressed, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not Visual source) return;

        var card = source.FindAncestorOfType<Border>(true);
        while (card is not null && card.DataContext is not TicketItemViewModel)
            card = card.FindAncestorOfType<Border>();

        if (card?.DataContext is TicketItemViewModel ticket) ticket.Open();
    }
}
