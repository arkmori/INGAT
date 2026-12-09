using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Ingat.App.ViewModels.Game;

namespace Ingat.App.Views.Game;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();

        // Enter submits the form, unless a button is focused (it handles Enter itself)
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        // Focus the first empty field when the screen appears
        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            var vm = DataContext as LoginViewModel;
            if (string.IsNullOrEmpty(vm?.Username)) UsernameBox.Focus();
            else PasswordBox.Focus();
        });
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is Button) return;

        if (DataContext is LoginViewModel vm && vm.LoginCommand.CanExecute(null))
        {
            vm.LoginCommand.Execute(null);
            e.Handled = true;
        }
    }
}