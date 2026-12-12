using Avalonia;
using Ingat.App.Views.Tutorial;
using Xunit;

namespace Ingat.App.Tests.ViewModels.Tutorial;

public class TutorialGeometryTests
{
    [Fact]
    public void Shadow_CoversEverythingExceptTheHoles()
    {
        var outer = new Rect(0, 0, 100, 100);
        var holes = new[] { new Rect(10, 10, 30, 20), new Rect(60, 50, 20, 40), new Rect(30, 15, 30, 10) };

        var pieces = TutorialGeometry.Shadow(outer, holes);

        for (int x = 0; x < 100; x++)
            for (int y = 0; y < 100; y++)
            {
                var p = new Point(x + 0.5, y + 0.5);
                bool inHole = holes.Any(h => h.Contains(p));
                int covered = pieces.Count(r => r.Contains(p));
                Assert.Equal(inHole ? 0 : 1, covered);
            }
    }

    [Fact]
    public void Shadow_WithNoHoles_IsTheWholeArea()
    {
        var pieces = TutorialGeometry.Shadow(new Rect(0, 0, 50, 40), Array.Empty<Rect>());
        Assert.Single(pieces);
    }
}
