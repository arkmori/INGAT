using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Ingat.App.ViewModels.Game;

namespace Ingat.App.Views.Game;

public partial class CreateAccountView : UserControl
{
    public CreateAccountView()
    {
        InitializeComponent();

        // Enter submits the form, unless a button is focused (it handles Enter itself)
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => UsernameBox.Focus());
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is Button) return;

        if (DataContext is CreateAccountViewModel vm && vm.CreateCommand.CanExecute(null))
        {
            vm.CreateCommand.Execute(null);
            e.Handled = true;
        }
    }
}