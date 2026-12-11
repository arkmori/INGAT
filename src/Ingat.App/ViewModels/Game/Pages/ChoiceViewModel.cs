using System.Windows.Input;
using System.ComponentModel;
using Avalonia.Threading;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>A button with a label: a ticket answer, or a button on the fake download site.</summary>
public sealed class ChoiceViewModel : INotifyPropertyChanged
{
    private bool _isWrongPulse;
    private double _shakeOffset;
    private DispatcherTimer? _wrongPulseTimer;
    private int _wrongPulseFrame;

    public ChoiceViewModel(string text, ICommand command)
    {
        Text = text;
        Command = command;
    }

    public string Text { get; }
    public ICommand Command { get; }
    public bool IsWrongPulse => _isWrongPulse;
    public double ShakeOffset => _shakeOffset;

    public void PulseWrong()
    {
        _wrongPulseTimer?.Stop();
        _wrongPulseFrame = 0;
        SetShakeOffset(-3);
        SetWrongPulse(false);
        SetWrongPulse(true);
        _wrongPulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _wrongPulseTimer.Tick += OnWrongPulseTick;
        _wrongPulseTimer.Start();
    }

    private void OnWrongPulseTick(object? sender, EventArgs e)
    {
        double[] offsets = { 3, -2, 2, 0, 0, 0 };
        if (_wrongPulseFrame >= offsets.Length)
        {
            _wrongPulseTimer?.Stop();
            SetWrongPulse(false);
            return;
        }

        SetShakeOffset(offsets[_wrongPulseFrame++]);
    }

    private void SetShakeOffset(double value)
    {
        if (_shakeOffset == value) return;
        _shakeOffset = value;
        PropertyChanged?.Invoke(this, new(nameof(ShakeOffset)));
    }

    private void SetWrongPulse(bool value)
    {
        if (_isWrongPulse == value) return;
        _isWrongPulse = value;
        PropertyChanged?.Invoke(this, new(nameof(IsWrongPulse)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
