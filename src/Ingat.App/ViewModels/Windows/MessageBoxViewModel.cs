using System.Windows.Input;

namespace Ingat.App.ViewModels.Windows;

/// <summary>A retro message box. The launcher sets Close after the window exists.</summary>
public sealed class MessageBoxViewModel : ViewModelBase
{
    public MessageBoxViewModel(string message)
    {
        Message = message;
        OkCommand = new RelayCommand(() => Close?.Invoke());
    }

    public string Message { get; }
    public string IconUri => "avares://Ingat.App/Assets/Icons/shield.png";
    public ICommand OkCommand { get; }
    public Action? Close { get; set; }
}
