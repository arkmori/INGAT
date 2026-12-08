using Avalonia;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Ingat.App.Cursors;

/// <summary>
/// Jeelh retro cursors for Avalonia.
/// Avalonia cannot load .cur/.ani files directly, so the original files (kept untouched in
/// Assets/Cursors/Original) were converted to PNG with their exact hotspots.
/// .ani files (Busy / Working In Background) are animated; Avalonia cursors are static,
/// so the first animation frame is used.
/// </summary>
public static class RetroCursors
{
    // Switch to ".../Png/Light/" to use the Jeelh-Cursor-Light set (hotspots are identical).
    private const string Root = "avares://Ingat.App/Assets/Cursors/Png/Dark/";

    public static Cursor Arrow { get; } = Load("normal.png", 2, 1, StandardCursorType.Arrow);
    public static Cursor Hand { get; } = Load("hand.png", 2, 3, StandardCursorType.Hand);
    public static Cursor IBeam { get; } = Load("text.png", 6, 8, StandardCursorType.Ibeam);
    public static Cursor Busy { get; } = Load("busy.png", 15, 15, StandardCursorType.Wait);
    public static Cursor Working { get; } = Load("working.png", 2, 1, StandardCursorType.AppStarting);
    public static Cursor Unavailable { get; } = Load("unavailable.png", 2, 1, StandardCursorType.No);
    public static Cursor Help { get; } = Load("help.png", 2, 3, StandardCursorType.Help);
    public static Cursor Move { get; } = Load("move.png", 15, 15, StandardCursorType.SizeAll);
    public static Cursor ResizeNS { get; } = Load("resize_ns.png", 15, 15, StandardCursorType.SizeNorthSouth);
    public static Cursor ResizeEW { get; } = Load("resize_ew.png", 15, 15, StandardCursorType.SizeWestEast);
    public static Cursor ResizeNWSE { get; } = Load("resize_nwse.png", 15, 15, StandardCursorType.TopLeftCorner);
    public static Cursor ResizeNESW { get; } = Load("resize_nesw.png", 15, 15, StandardCursorType.TopRightCorner);

    private static Cursor Load(string file, int hotX, int hotY, StandardCursorType fallback)
    {
        try
        {
            using var stream = AssetLoader.Open(new Uri(Root + file));
            return new Cursor(new Bitmap(stream), new PixelPoint(hotX, hotY));
        }
        catch (Exception)
        {
            // If an asset fails to load, the app still works with the system cursor.
            return new Cursor(fallback);
        }
    }
}
