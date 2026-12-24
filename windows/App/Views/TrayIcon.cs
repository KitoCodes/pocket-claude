using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;
using Point = System.Windows.Point;

namespace PocketClaude;

/// The small laptop by the clock. The shape tells the state, because the colour has to fit the taskbar:
/// tucked into the pocket when off, peeking out when on, an exclamation mark when it needs help.
sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon icon = new();
    private (Mood, bool, int)? shown;
    private IntPtr handle;

    public TrayIcon(Action open, Action openWindow, Action openSettings, Action quit)
    {
        icon.MouseClick += (_, click) => { if (click.Button == Forms.MouseButtons.Left) open(); };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => openWindow());
        menu.Items.Add("Settings", null, (_, _) => openSettings());
        menu.Items.Add("Quit", null, (_, _) => quit());
        icon.ContextMenuStrip = menu;
    }

    public void Show(PanelState state)
    {
        icon.Text = $"Pocket Claude: {state.Headline}";
        var look = (state.Mood, Palette.IsTaskbarDark, Forms.SystemInformation.SmallIconSize.Width);
        if (shown == look) return;
        shown = look;
        var old = handle;
        using (var bitmap = ToBitmap(Render(look.Mood, look.IsTaskbarDark ? Colors.White : Colors.Black, look.Width))) handle = bitmap.GetHicon();
        icon.Icon = System.Drawing.Icon.FromHandle(handle);
        icon.Visible = true;
        if (old != IntPtr.Zero) Native.DestroyIcon(old);
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        if (handle != IntPtr.Zero) Native.DestroyIcon(handle);
        handle = IntPtr.Zero;
    }

    private static Bitmap ToBitmap(BitmapSource picture)
    {
        var bitmap = new Bitmap(picture.PixelWidth, picture.PixelHeight, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
        picture.CopyPixels(Int32Rect.Empty, data.Scan0, data.Stride * data.Height, data.Stride);
        bitmap.UnlockBits(data);
        return bitmap;
    }

    // MARK: Drawing, on 18 by 18 points

    public static BitmapSource Render(Mood mood, System.Windows.Media.Color color, int size)
    {
        var drawing = new DrawingVisual();
        using (var pen = drawing.RenderOpen())
        {
            pen.PushTransform(new ScaleTransform(size / 18.0, size / 18.0));
            pen.DrawGeometry(Palette.Brush(color), null, Shape(mood));
        }
        var picture = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        picture.Render(drawing);
        return picture;
    }

    private static Geometry Shape(Mood mood)
    {
        Geometry laptop = Round(2.5, mood == Mood.Asleep ? 5 : 1, 13, 10, 2.2);
        if (mood is Mood.Waking or Mood.Ready) laptop = Without(Without(laptop, Pill(5.4, 3.2, 1.8, 3.4)), Pill(10.8, 3.2, 1.8, 3.4));
        if (mood == Mood.NeedsHelp) laptop = Without(Without(laptop, Pill(8, 2.3, 2, 3.4)), Pill(8, 6.4, 2, 2));
        var pocket = new PathGeometry
        {
            Figures =
            {
                new PathFigure
                {
                    StartPoint = new Point(1.5, 9.5), IsClosed = true,
                    Segments =
                    {
                        new BezierSegment(new Point(6, 11), new Point(12, 11), new Point(16.5, 9.5), true),
                        new LineSegment(new Point(16.1, 14), true),
                        new BezierSegment(new Point(15.9, 15.8), new Point(12, 16.6), new Point(9, 17.5), true),
                        new BezierSegment(new Point(6, 16.6), new Point(2.1, 15.8), new Point(1.9, 14), true),
                    },
                },
            },
        };
        // A gap keeps the laptop and the pocket apart.
        var gap = Geometry.Combine(pocket, pocket.GetWidenedPathGeometry(new System.Windows.Media.Pen(System.Windows.Media.Brushes.Black, 2.4)), GeometryCombineMode.Union, null);
        return Geometry.Combine(Without(laptop, gap), pocket, GeometryCombineMode.Union, null);
    }

    private static Geometry Without(Geometry from, Geometry hole) => Geometry.Combine(from, hole, GeometryCombineMode.Exclude, null);
    private static Geometry Pill(double x, double y, double width, double height) => Round(x, y, width, height, width / 2);
    private static Geometry Round(double x, double y, double width, double height, double corner) => new RectangleGeometry(new Rect(x, y, width, height), corner, corner);
}
