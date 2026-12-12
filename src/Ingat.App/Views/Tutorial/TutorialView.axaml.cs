using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ingat.App.ViewModels.Tutorial;

namespace Ingat.App.Views.Tutorial;

/// <summary>
/// Draws the tutorial: a light black shadow over everything except the controls the current step asks for
/// (found through <see cref="TutorialTarget"/>), and keeps Mane-san out of the way of them.
/// View plumbing only: what each step asks for lives in TutorialViewModel.
/// </summary>
public partial class TutorialView : UserControl
{
    private const double HolePadding = 6;
    private const double DockMargin = 16;
    private static readonly IBrush ShadowBrush = new SolidColorBrush(Color.FromArgb(0x8C, 0, 0, 0));
    private static readonly IBrush FrameBrush = new SolidColorBrush(Color.Parse("#FFD34D"));

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private TutorialViewModel? _vm;
    private string _lastLayout = "";

    public TutorialView()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Update();
        DataContextChanged += (_, _) => Attach();
    }

    private void Attach()
    {
        if (_vm is not null) _vm.PropertyChanged -= OnVmChanged;
        _vm = DataContext as TutorialViewModel;
        if (_vm is not null) _vm.PropertyChanged += OnVmChanged;
        OnVmChanged(null, null!);
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_vm is { IsActive: true })
        {
            _lastLayout = ""; // draw again for the new step
            if (!_timer.IsEnabled) _timer.Start();
            Update();
        }
        else
        {
            _timer.Stop();
            ShadowLayer.Children.Clear();
            FrameLayer.Children.Clear();
            _lastLayout = "";
        }
    }

    /// <summary>
    /// True when this key press must be ignored: Escape always, and Tab / Enter / Space while the keyboard focus is
    /// on something the step did not ask for (so the shadowed parts cannot be used from the keyboard either).
    /// </summary>
    public bool ShouldBlockKey(KeyEventArgs e)
    {
        if (_vm is not { IsBlocking: true }) return false;
        if (e.Key == Key.Escape) return true;
        if (e.Key is not (Key.Tab or Key.Enter or Key.Space or Key.Return)) return false;
        if (e.Source is not Visual source) return false;
        if (_vm.Targets.Count == 0) return !IsInsideThis(source);

        foreach (var visual in source.GetSelfAndVisualAncestors())
        {
            if (ReferenceEquals(visual, this)) return false;
            if (visual is Control c && TutorialTarget.GetId(c) is { } id && _vm.Targets.Contains(id)) return false;
        }

        return true;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is not { TapToContinue: true }) return;
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null) return;
        _vm.NextCommand.Execute(null);
        e.Handled = true;
    }

    private bool IsInsideThis(Visual source) => source.GetSelfAndVisualAncestors().Any(v => ReferenceEquals(v, this));

    // ---------- Drawing ----------
    private void Update()
    {
        if (_vm is not { IsActive: true } || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        if (!_vm.IsBlocking)
        {
            ShadowLayer.Children.Clear();
            FrameLayer.Children.Clear();
            _lastLayout = "";
            return;
        }

        var holes = FindHoles(_vm.Targets);
        bool expectsTarget = _vm.Targets.Count > 0;
        bool missing = expectsTarget && holes.Count == 0;

        // Only redraw when something moved
        string layout = string.Join(";", holes.Select(h => $"{h.X:0},{h.Y:0},{h.Width:0},{h.Height:0}"))
            + $"|{missing}|{Bounds.Width:0}x{Bounds.Height:0}";
        if (layout != _lastLayout)
        {
            _lastLayout = layout;
            Draw(holes, missing);
        }

        PlaceDock(holes);
    }

    private void Draw(List<Rect> holes, bool missing)
    {
        ShadowLayer.Children.Clear();
        FrameLayer.Children.Clear();

        var whole = new Rect(0, 0, Bounds.Width, Bounds.Height);

        // The target is not on screen (yet): still shadow, but never block, so the player cannot get stuck
        var pieces = missing ? new List<Rect> { whole } : TutorialGeometry.Shadow(whole, holes);
        foreach (var piece in pieces)
        {
            var shade = new Rectangle { Width = piece.Width, Height = piece.Height, Fill = ShadowBrush, IsHitTestVisible = !missing };
            Canvas.SetLeft(shade, piece.X);
            Canvas.SetTop(shade, piece.Y);
            ShadowLayer.Children.Add(shade);
        }

        foreach (var hole in holes)
        {
            var frame = new Border
            {
                Width = hole.Width, Height = hole.Height, BorderBrush = FrameBrush, BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4), IsHitTestVisible = false,
            };
            Canvas.SetLeft(frame, hole.X);
            Canvas.SetTop(frame, hole.Y);
            FrameLayer.Children.Add(frame);
        }
    }

    // The visible controls whose TutorialTarget id the step asks for, in this view's coordinates
    private List<Rect> FindHoles(IReadOnlyList<string> ids)
    {
        var result = new List<Rect>();
        if (ids.Count == 0 || this.GetVisualRoot() is not Visual root) return result;

        var area = new Rect(0, 0, Bounds.Width, Bounds.Height);
        foreach (var visual in root.GetVisualDescendants())
        {
            if (visual is not Control control) continue;
            if (TutorialTarget.GetId(control) is not { } id || !ids.Contains(id)) continue;
            if (!control.IsEffectivelyVisible || control.Bounds.Width <= 0 || control.Bounds.Height <= 0) continue;
            if (control.TransformToVisual(this) is not { } matrix) continue;

            var rect = new Rect(0, 0, control.Bounds.Width, control.Bounds.Height).TransformToAABB(matrix).Inflate(HolePadding);
            foreach (var clip in control.GetVisualAncestors().Where(a => a.ClipToBounds))
                if (clip.TransformToVisual(this) is { } toView)
                    rect = rect.Intersect(new Rect(clip.Bounds.Size).TransformToAABB(toView));
            rect = rect.Intersect(area);
            if (rect.Width > 0 && rect.Height > 0) result.Add(rect);
        }

        return result;
    }

    // Bottom left by default; at the top left when a highlighted control would be covered
    private void PlaceDock(List<Rect> holes)
    {
        if (!DialogueDock.IsVisible || DialogueDock.Bounds.Width <= 0) return;

        double w = DialogueDock.Bounds.Width + DockMargin, h = DialogueDock.Bounds.Height + DockMargin * 3;
        var bottom = new Rect(0, Math.Max(0, Bounds.Height - h), w, h);
        var top = new Rect(0, 0, w, h);

        bool hitsBottom = holes.Any(x => x.Intersects(bottom));
        bool hitsTop = holes.Any(x => x.Intersects(top));
        var wanted = hitsBottom && !hitsTop ? VerticalAlignment.Top : VerticalAlignment.Bottom;

        if (DialogueDock.VerticalAlignment != wanted)
        {
            DialogueDock.VerticalAlignment = wanted;
            DialogueDock.Margin = wanted == VerticalAlignment.Top ? new Thickness(16) : new Thickness(0);
        }
    }
}
