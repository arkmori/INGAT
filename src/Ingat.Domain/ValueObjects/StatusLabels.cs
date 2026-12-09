using Ingat.Domain.Enums;

namespace Ingat.Domain.ValueObjects;

public static class StatusLabels
{
    public static string Of(EntryStatus status) => status switch
    {
        EntryStatus.InTransit => "In Transit",
        EntryStatus.PendingPick => "Pending Pick",
        EntryStatus.OnHold => "On Hold",
        EntryStatus.ExpiredWrittenOff => "Expired – Written Off",
        _ => status.ToString()
    };

    public static string Of(OrderStatus status) => status switch
    {
        OrderStatus.PendingReview => "Pending Review",
        _ => status.ToString()
    };

    public static string Of(OrderType type) => type == OrderType.Purchase ? "Purchase order" : "Sales order";

    public static string Of(Direction direction) => direction.ToString();
}
