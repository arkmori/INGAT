using System.Windows.Input;
using Ingat.Application.DTOs;

namespace Ingat.App.ViewModels.Game.Pages;

/// <summary>The side-by-side check of one order. Accept, Deny and the flags come from the order's own row.</summary>
public sealed class OrderCheckViewModel : ViewModelBase
{
    public OrderCheckViewModel(OrderRowViewModel row, OrderComparisonDto comparison, Action onClose)
    {
        Row = row;
        Comparison = comparison;
        BackCommand = new RelayCommand(onClose);
    }

    public OrderRowViewModel Row { get; }
    public OrderComparisonDto Comparison { get; }

    public string Title => $"Check {Comparison.Order.OrderNumber}";
    public string Subtitle => $"{Comparison.Order.TypeText} - {Comparison.Order.Company}";
    public bool EntryFound => Comparison.EntryFound;
    public string Summary => Comparison.Summary;
    public IReadOnlyList<ComparisonRowDto> Rows => Comparison.Rows;

    public ICommand BackCommand { get; }
}