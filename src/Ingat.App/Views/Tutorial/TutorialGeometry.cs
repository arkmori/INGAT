using Avalonia;

namespace Ingat.App.Views.Tutorial;

public static class TutorialGeometry
{
    /// <summary>
    /// The shadow: <paramref name="outer"/> minus every hole, as plain rectangles. Plain rectangles keep clicks
    /// reliable: the shadow blocks the mouse, the holes let it through.
    /// </summary>
    public static List<Rect> Shadow(Rect outer, IEnumerable<Rect> holes)
    {
        var pieces = new List<Rect> { outer };

        foreach (var hole in holes)
        {
            var next = new List<Rect>();
            foreach (var piece in pieces)
            {
                var cut = piece.Intersect(hole);
                if (cut.Width <= 0 || cut.Height <= 0)
                {
                    next.Add(piece);
                    continue;
                }

                if (cut.Top > piece.Top) next.Add(new Rect(piece.Left, piece.Top, piece.Width, cut.Top - piece.Top));
                if (cut.Bottom < piece.Bottom) next.Add(new Rect(piece.Left, cut.Bottom, piece.Width, piece.Bottom - cut.Bottom));
                if (cut.Left > piece.Left) next.Add(new Rect(piece.Left, cut.Top, cut.Left - piece.Left, cut.Height));
                if (cut.Right < piece.Right) next.Add(new Rect(cut.Right, cut.Top, piece.Right - cut.Right, cut.Height));
            }

            pieces = next;
        }

        return pieces;
    }
}
