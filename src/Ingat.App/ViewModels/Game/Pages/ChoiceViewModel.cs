using System.Windows.Input;
using System.ComponentModel;
using Avalonia.Threading;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>A button with a label: a ticket answer, or a button on the fake download site.</summary>
public sealed class ChoiceViewModel : INotifyPropertyChanged
{
    private bool _isWrongPulse;
    private DispatcherTimer? _wrongPulseTimer;

    public ChoiceViewModel(string text, ICommand command)
    {
        Text = text;
        Command = command;
    }

    public string Text { get; }
    public ICommand Command { get; }
    public bool IsWrongPulse => _isWrongPulse;

    public void PulseWrong()
    {
        _wrongPulseTimer?.Stop();
        SetWrongPulse(false);
        Dispatcher.UIThread.Post(() =>
        {
            SetWrongPulse(true);
            _wrongPulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
            _wrongPulseTimer.Tick += (_, _) =>
            {
                _wrongPulseTimer?.Stop();
                SetWrongPulse(false);
            };
            _wrongPulseTimer.Start();
        }, DispatcherPriority.Background);
    }

    private void SetWrongPulse(bool value)
    {
        if (_isWrongPulse == value) return;
        _isWrongPulse = value;
        PropertyChanged?.Invoke(this, new(nameof(IsWrongPulse)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
