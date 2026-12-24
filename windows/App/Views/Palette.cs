using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace PocketClaude;

/// The colours of a window, light or dark. Views ask for them by name, so they change by themselves.
static class Palette
{
    public const string Window = "WindowColor", Text = "TextColor", Quiet = "QuietColor", Card = "CardColor", Button = "ButtonColor",
        ButtonHover = "ButtonHoverColor", Line = "LineColor", SwitchOff = "SwitchOffColor", Note = "NoteColor", Accent = "AccentColor", AccentText = "AccentTextColor";

    private static readonly ResourceDictionary Controls = new() { Source = new Uri("/Pocket-Claude;component/Views/Controls.xaml", UriKind.Relative) };

    public static bool IsDark(Appearance choice) => choice == Appearance.Dark || (choice == Appearance.Automatic && Personal("AppsUseLightTheme") == 0);
    /// The taskbar has a setting of its own.
    public static bool IsTaskbarDark => Personal("SystemUsesLightTheme") != 1;

    private static int? Personal(string name)
    {
        try { return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", name, null) as int?; }
        catch (Exception error) when (error is System.Security.SecurityException or System.IO.IOException) { return null; }
    }

    public static void Paint(FrameworkElement root, bool dark)
    {
        var all = root.Resources;
        if (!all.MergedDictionaries.Contains(Controls)) all.MergedDictionaries.Add(Controls);
        void Set(string name, uint light, uint night, Color contrast) => all[name] = Brush(SystemParameters.HighContrast ? contrast : Hex(dark ? night : light));
        Set(Window, 0xFFFFFFFF, 0xFF1E1E1E, SystemColors.WindowColor);
        Set(Text, 0xFF262626, 0xFFE8E8E8, SystemColors.WindowTextColor);
        Set(Quiet, 0xFF666666, 0xFFA6A6A6, SystemColors.WindowTextColor);
        Set(Card, 0xFFF2F2F2, 0xFF2A2A2A, SystemColors.WindowColor);
        Set(Button, 0xFFE4E4E4, 0xFF3A3A3A, SystemColors.WindowColor);
        Set(ButtonHover, 0xFFD8D8D8, 0xFF464646, SystemColors.WindowColor);
        Set(Line, 0xFFDDDDDD, 0xFF3C3C3C, SystemColors.WindowTextColor);
        Set(SwitchOff, 0xFF8E8E8E, 0xFF6A6A6A, SystemColors.GrayTextColor);
        Set(Note, 0x26FF9500, 0x30FF9F0A, SystemColors.WindowColor);
        Set(Accent, 0xFF0A62D0, 0xFF1F6FEB, SystemColors.HighlightColor);
        Set(AccentText, 0xFFFFFFFF, 0xFFFFFFFF, SystemColors.HighlightTextColor);
        if (root is Window window) PaintFrame(window, dark);
    }

    private static void PaintFrame(Window window, bool dark)
    {
        var handle = new WindowInteropHelper(window).EnsureHandle();
        var value = dark ? 1 : 0;
        const int darkFrame = 20, darkFrameBefore2020 = 19;
        if (Native.DwmSetWindowAttribute(handle, darkFrame, ref value, 4) != 0) Native.DwmSetWindowAttribute(handle, darkFrameBefore2020, ref value, 4);
    }

    public static Color Hex(uint argb) => Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    public static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}

/// The laptop's colours, top and bottom of its screen. Dark enough for the white face to show.
static class LaptopColors
{
    private static Color Rgb(double red, double green, double blue) => Color.FromRgb((byte)Math.Round(red * 255), (byte)Math.Round(green * 255), (byte)Math.Round(blue * 255));

    public static (Color Top, Color Bottom) Of(Mood mood, Theme theme = Theme.Mint) => mood switch
    {
        Mood.Asleep => Asleep(theme),
        Mood.Waking => (Rgb(0.36, 0.62, 0.95), Rgb(0.20, 0.42, 0.82)),
        Mood.Ready => Ready(theme),
        _ => (Rgb(0.98, 0.67, 0.30), Rgb(0.88, 0.45, 0.16)),
    };

    private static (Color, Color) Ready(Theme theme) => theme switch
    {
        Theme.Lime => (Rgb(0.58, 0.76, 0.24), Rgb(0.36, 0.55, 0.10)),
        Theme.Lavender => (Rgb(0.70, 0.54, 0.96), Rgb(0.50, 0.33, 0.80)),
        Theme.Rose => (Rgb(0.96, 0.52, 0.70), Rgb(0.80, 0.30, 0.52)),
        _ => (Rgb(0.27, 0.76, 0.55), Rgb(0.10, 0.56, 0.42)),
    };

    private static (Color, Color) Asleep(Theme theme) => theme switch
    {
        Theme.Lime => (Rgb(0.42, 0.47, 0.35), Rgb(0.27, 0.31, 0.22)),
        Theme.Lavender => (Rgb(0.45, 0.40, 0.54), Rgb(0.30, 0.25, 0.38)),
        Theme.Rose => (Rgb(0.52, 0.39, 0.45), Rgb(0.36, 0.25, 0.30)),
        _ => (Rgb(0.42, 0.45, 0.68), Rgb(0.27, 0.29, 0.50)),
    };
}
