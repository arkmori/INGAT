namespace Ingat.App.ViewModels.Desktop;

/// <summary>The invisible grid that desktop icons snap to.</summary>
public static class DesktopGrid
{
    public const double CellWidth = 96;
    public const double CellHeight = 104;
    public const double Margin = 8;

    private const double MaxCell = 10000;

    public static int ColumnCount(double width) => Math.Max(1, (int)((width - Margin * 2) / CellWidth));
    public static int RowCount(double height) => Math.Max(1, (int)((height - Margin * 2) / CellHeight));

    public static double XOf(int column) => Margin + column * CellWidth;
    public static double YOf(int row) => Margin + row * CellHeight;

    // Nearest cell to a pixel position (never negative)
    public static int ColumnOf(double x) =>
        (int)Math.Clamp(Math.Round((x - Margin) / CellWidth, MidpointRounding.AwayFromZero), 0, MaxCell);

    public static int RowOf(double y) =>
        (int)Math.Clamp(Math.Round((y - Margin) / CellHeight, MidpointRounding.AwayFromZero), 0, MaxCell);
}