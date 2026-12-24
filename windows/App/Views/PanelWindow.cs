using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PocketClaude;

/// A window that is always exactly as big as its content. Closing it only hides it, unless it closes for good.
sealed class PanelWindow : Window
{
    private static readonly Uri Picture = new("pack://application:,,,/Pocket-Claude;component/Icon.ico");
    private readonly bool closesForGood;

    public PanelWindow(string title, UIElement content, bool closesForGood = false)
    {
        this.closesForGood = closesForGood;
        Title = title;
        // Only a very small screen, or very large text, needs to scroll.
        Content = new System.Windows.Controls.ScrollViewer { Content = content, VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto, Focusable = false };
        MaxHeight = SystemParameters.WorkArea.Height;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Icon = BitmapFrame.Create(Picture);
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        SetResourceReference(BackgroundProperty, Palette.Window);
    }

    public void Present()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Native.SetForegroundWindow(new WindowInteropHelper(this).Handle);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (closesForGood || Application.Current?.Dispatcher.HasShutdownStarted != false) return;
        e.Cancel = true;
        Hide();
    }
}

/// The panel next to the clock. It goes away when you click somewhere else.
sealed class Flyout : Window
{
    private DateTime hiddenAt;

    public Flyout(UIElement content)
    {
        Title = "Pocket Claude";
        var edge = new System.Windows.Controls.Border { Child = content, BorderThickness = new Thickness(1) };
        edge.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, Palette.Line);
        Content = edge;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        ShowInTaskbar = false;
        Topmost = true;
        UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SetResourceReference(BackgroundProperty, Palette.Window);
        Deactivated += (_, _) => { if (IsVisible) { hiddenAt = DateTime.UtcNow; Hide(); } };
        SizeChanged += (_, _) => Place();
        SourceInitialized += (_, _) =>
        {
            const int corners = 33;
            var round = 2;
            Native.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, corners, ref round, 4); // Windows 11 only
        };
        KeyDown += (_, press) => { if (press.Key == System.Windows.Input.Key.Escape) Hide(); };
    }

    public void Toggle()
    {
        // Clicking the icon while this is open already hid it.
        if (IsVisible) { Hide(); return; }
        if (DateTime.UtcNow - hiddenAt < TimeSpan.FromMilliseconds(400)) return;
        Show();
        Place();
        Activate();
        Native.SetForegroundWindow(new WindowInteropHelper(this).Handle);
    }

    private void Place()
    {
        const double space = 12;
        var desk = SystemParameters.WorkArea;
        Left = desk.Right - ActualWidth - space;
        Top = desk.Bottom - ActualHeight - space;
    }
}
