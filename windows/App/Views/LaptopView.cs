using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace PocketClaude;

/// The laptop character: eyes closed when asleep, open when awake.
sealed class LaptopView : Canvas
{
    private const double Middle = 70, ScreenTop = 12;
    private readonly GradientStop top = new() { Offset = 0 }, bottom = new() { Offset = 1 };
    private readonly Canvas face = new(), badge = new();
    private readonly ScaleTransform hop = new(1, 1, Middle, 89);
    private Mood? mood;
    private Theme theme;

    public LaptopView(double scale = 1)
    {
        Width = 140;
        Height = 90;
        HorizontalAlignment = HorizontalAlignment.Center;
        if (scale != 1) LayoutTransform = new ScaleTransform(scale, scale);
        RenderTransform = hop;
        IsHitTestVisible = false;
        Put(this, new Rectangle { Width = 104, Height = 68, RadiusX = 12, RadiusY = 12, Fill = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1), GradientStops = { top, bottom } } }, 18, ScreenTop);
        Put(this, new Border { Width = 132, Height = 9, CornerRadius = new CornerRadius(0, 0, 7, 7), Background = Palette.Brush(Color.FromRgb(184, 184, 184)) }, 4, 80);
        Put(this, new Rectangle { Width = 24, Height = 3, RadiusX = 1.5, RadiusY = 1.5, Fill = Palette.Brush(Color.FromRgb(140, 140, 140)) }, Middle - 12, 80);
        Children.Add(face);
        Children.Add(badge);
    }

    public void Show(Mood newMood, Theme newTheme)
    {
        if (mood == newMood && theme == newTheme) return;
        var before = mood;
        (mood, theme) = (newMood, newTheme);
        var colors = LaptopColors.Of(newMood, newTheme);
        var moves = before != null && Motion.IsWelcome && IsVisible;
        Paint(top, colors.Top, moves);
        Paint(bottom, colors.Bottom, moves);
        if (before == newMood && badge.Children.Count > 0) { DrawBadge(newMood, colors.Bottom); return; }
        DrawFace(newMood, opensEyes: moves && before == Mood.Asleep);
        DrawBadge(newMood, colors.Bottom);
        if (moves && newMood == Mood.Ready) Hop();
    }

    private static void Paint(GradientStop stop, Color color, bool animated)
    {
        stop.BeginAnimation(GradientStop.ColorProperty, null);
        if (animated) stop.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(stop.Color, color, TimeSpan.FromSeconds(0.35)) { EasingFunction = Motion.EaseOut, FillBehavior = FillBehavior.Stop });
        stop.Color = color;
    }

    /// One small hop when it's safe to close the lid.
    private void Hop()
    {
        var jump = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new EasingDoubleKeyFrame(1.05, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.12)), Motion.EaseOut),
                new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.57)), new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 }),
            },
            FillBehavior = FillBehavior.Stop,
        };
        hop.BeginAnimation(ScaleTransform.ScaleXProperty, jump);
        hop.BeginAnimation(ScaleTransform.ScaleYProperty, jump);
    }

    // MARK: Face

    private void DrawFace(Mood now, bool opensEyes)
    {
        face.Children.Clear();
        const double eyes = ScreenTop + 26, mouth = ScreenTop + 44;
        foreach (var x in new[] { Middle - 17.5, Middle + 17.5 })
        {
            if (now == Mood.Asleep) { face.Children.Add(Curve(x, eyes, 13, 5, up: false)); continue; }
            var eye = Pill(x, eyes, 9, 13);
            face.Children.Add(eye);
            if (!opensEyes) continue;
            // Eyelids: the eye grows from a slit to its full size.
            var lid = new ScaleTransform(1, 1, 4.5, 6.5);
            eye.RenderTransform = lid;
            lid.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(3.0 / 13, 1, TimeSpan.FromSeconds(0.2)) { EasingFunction = Motion.EaseOut });
        }
        face.Children.Add(now switch
        {
            Mood.Asleep => Pill(Middle, mouth, 9, 3),
            Mood.Waking => Pill(Middle, mouth, 8, 8),
            Mood.Ready => Curve(Middle, mouth, 22, 8, up: false),
            _ => Curve(Middle, mouth, 16, 5, up: true),
        });
    }

    private static Shape Pill(double x, double y, double width, double height)
    {
        var round = Math.Min(width, height) / 2;
        var pill = new Rectangle { Width = width, Height = height, RadiusX = round, RadiusY = round, Fill = Brushes.White };
        SetLeft(pill, x - width / 2);
        SetTop(pill, y - height / 2);
        return pill;
    }

    /// A simple arc: a smile, or a frown when `up` is true.
    private static Shape Curve(double x, double y, double width, double height, bool up)
    {
        var (left, right, high, low) = (x - width / 2, x + width / 2, y - height / 2, y + height / 2);
        var ends = up ? low : high;
        var middle = up ? high - height : low + height;
        var figure = new PathFigure { StartPoint = new Point(left, ends), IsFilled = false, Segments = { new QuadraticBezierSegment(new Point(x, middle), new Point(right, ends), true) } };
        return Line(new PathGeometry { Figures = { figure } }, 3);
    }

    private static Path Line(Geometry shape, double width) =>
        new() { Data = shape, Stroke = Brushes.White, StrokeThickness = width, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };

    // MARK: Badge

    private void DrawBadge(Mood now, Color color)
    {
        badge.Children.Clear();
        Put(badge, new Ellipse { Width = 28, Height = 28, Fill = Palette.Brush(color), Stroke = Brushes.White, StrokeThickness = 2 }, 112, 0);
        const double x = 126, y = 14;
        switch (now)
        {
            case Mood.Asleep:
                badge.Children.Add(Zed(x - 6.5, y - 6, 6));
                badge.Children.Add(Zed(x + 1.5, y - 1.5, 5));
                badge.Children.Add(Zed(x - 3, y + 3, 4));
                break;
            case Mood.Waking: Put(badge, new WaitingDots(), x - 8.5, y - 2); break;
            case Mood.Ready:
                badge.Children.Add(Pill(x, y, 4, 4));
                foreach (var side in new[] { -1, 1 })
                    foreach (var (near, high) in new[] { (4.0, 2.8), (7.2, 5.2) }) badge.Children.Add(Line(Wave(x + side * near, y, high, side), 1.7));
                break;
            default:
                badge.Children.Add(Pill(x, y - 2.5, 3, 9));
                badge.Children.Add(Pill(x, y + 5, 3, 3));
                break;
        }
    }

    private static Path Zed(double x, double y, double size) =>
        Line(new PathGeometry { Figures = { new PathFigure { StartPoint = new Point(x, y), IsFilled = false, Segments = { new PolyLineSegment(new[] { new Point(x + size * 0.85, y), new Point(x, y + size), new Point(x + size * 0.85, y + size) }, true) } } } }, 1.6);

    private static Geometry Wave(double x, double y, double high, int side) =>
        new PathGeometry { Figures = { new PathFigure { StartPoint = new Point(x - side * high * 0.3, y - high), IsFilled = false, Segments = { new QuadraticBezierSegment(new Point(x + side * high * 0.45, y), new Point(x - side * high * 0.3, y + high), true) } } } };

    private static void Put(Canvas on, UIElement what, double x, double y)
    {
        SetLeft(what, x);
        SetTop(what, y);
        on.Children.Add(what);
    }
}
