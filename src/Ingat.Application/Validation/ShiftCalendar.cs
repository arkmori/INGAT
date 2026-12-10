namespace Ingat.Application.Validation;

/// <summary>Shift 1 is Monday, shift 5 is Friday.</summary>
public static class ShiftCalendar
{
    private static readonly string[] Days = { "Mon", "Tue", "Wed", "Thu", "Fri" };

    public static string ShortDay(int shift) => Days[Math.Clamp(shift - 1, 0, Days.Length - 1)];

    public static string Sent(int shift, int minuteOfDay) => $"{ShortDay(shift)} {minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
}
