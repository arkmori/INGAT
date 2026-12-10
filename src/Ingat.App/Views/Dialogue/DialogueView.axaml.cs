using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ingat.App.ViewModels.Dialogue;

namespace Ingat.App.Views.Dialogue;

/// <summary>View plumbing only: keyboard / mouse shortcuts and focus. The lines themselves live in the ViewModel.</summary>
public partial class DialogueView : UserControl
{
    public DialogueView()
    {
        InitializeComponent();

        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        // Take the keyboard focus when the scene appears so Enter / Space work right away
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && IsVisible) Dispatcher.UIThread.Post(() => Focus());
        };

        // Put the cursor in the name box when the name prompt opens
        DataContextChanged += (_, _) =>
        {
            if (DataContext is not DialogueViewModel vm) return;
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DialogueViewModel.IsNameInput) && vm.IsNameInput)
                    Dispatcher.UIThread.Post(() => NameBox.Focus());
            };
        };
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not DialogueViewModel vm) return;

        if (e.Key == Key.Enter && e.Source is TextBox)
        {
            vm.ConfirmNameCommand.Execute(null);
            e.Handled = true;
            return;
        }

        // A focused button handles Enter / Space itself
        if (e.Source is Button || vm.IsNameInput) return;

        if (e.Key is Key.Enter or Key.Space)
        {
            vm.AdvanceCommand.Execute(null);
            e.Handled = true;
        }
    }

    // Clicking anywhere on the scene moves to the next line (buttons keep their own behaviour)
    private void OnScenePressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not DialogueViewModel vm) return;
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null) return;
        vm.AdvanceCommand.Execute(null);
    }
}
