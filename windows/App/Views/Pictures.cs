using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PocketClaude;

/// Draws the real views in every state, light and dark, into a folder. `Pocket-Claude.exe --pictures FOLDER`
static class Pictures
{
    private static string folder = "";

    public static int Draw(string into)
    {
        folder = Path.GetFullPath(into);
        Directory.CreateDirectory(folder);
        Motion.Off = true;
        _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try { DrawAll(); return 0; }
        catch (Exception error) { File.WriteAllText(Path.Combine(folder, "error.txt"), error.ToString()); return 1; }
    }

    private static PanelState Off() => new() { BatteryPercent = 87, OnBattery = true, FolderName = "Projects" };
    private static PanelState On(RemoteState remote) { var state = Off(); (state.IsOn, state.KeptAwake, state.Remote) = (true, true, remote); return state; }
    private static PanelState With(PanelState state, Action<PanelState> change) { change(state); return state; }

    private static void DrawAll()
    {
        var setup = RemoteState.NeedsSetup("Press the button, then type y and press Enter.");
        var lowBattery = With(Off(), s => { s.BatteryPercent = 15; s.Notice = "Turned off automatically. Battery is at 15%. Charge above 15% or plug in."; });
        foreach (var (name, state) in new[]
        {
            ("off", Off()), ("busy", With(Off(), s => s.IsBusy = true)), ("connecting", On(RemoteState.Starting)), ("ready", On(RemoteState.Connected)), ("ready-claude-app", On(RemoteState.ServedByClaudeApp)),
            ("ready-no-lid", With(On(RemoteState.Connected), s => { s.HasLid = false; s.BatteryPercent = null; s.OnBattery = false; s.CanTellHeat = false; })),
            ("ready-plugged-in", With(On(RemoteState.Connected), s => s.OnBattery = false)),
            ("try-first", With(On(RemoteState.Connected), s => s.Trust = Trust.Untested)), ("fell-asleep", With(On(RemoteState.Connected), s => { s.Trust = Trust.FellAsleep; s.Notice = "Your PC fell asleep while the lid was closed. It woke up at 14:05."; })),
            ("setup", On(setup)), ("sign-in", On(RemoteState.NeedsSetup("Press the button, then sign in to Claude."))), ("retrying", On(RemoteState.Retrying("Connection dropped."))),
            ("may-doze", With(On(RemoteState.Connected), s => s.KeptAwake = false)), ("cant-sleep", With(Off(), s => s.KeptAwake = true)), ("low-battery", lowBattery),
            ("idle", With(Off(), s => s.Notice = "Turned off automatically. No Claude agent worked for an hour.")),
            ("no-heat-sensor", With(Off(), s => s.CanTellHeat = false)),
            ("long-folder", With(Off(), s => s.FolderName = "My very long project folder name that goes on")),
        }) Panel(name, state, Theme.Mint);
        foreach (Theme theme in Enum.GetValues(typeof(Theme)))
            foreach (var (name, state) in new[] { ("off", Off()), ("connecting", On(RemoteState.Starting)), ("ready", On(RemoteState.Connected)) }) Panel($"theme-{theme.ToString().ToLowerInvariant()}-{name}", state, theme);

        Both("settings", () => new SettingsView(new PocketController(), () => { }, () => { }));

        var fresh = With(Off(), s => { s.HasFolder = false; s.FolderName = "Choose…"; });
        foreach (var (name, step, state, claude) in new[]
        {
            ("1", 0, fresh, ClaudeCode.Checking), ("2-checking", 1, fresh, ClaudeCode.Checking), ("2-missing", 1, fresh, ClaudeCode.Missing), ("2-signed-out", 1, fresh, ClaudeCode.SignedOut), ("2", 1, fresh, ClaudeCode.Ready),
            ("3-no-folder", 2, fresh, ClaudeCode.Ready), ("3", 2, Off(), ClaudeCode.Ready), ("4", 3, Off(), ClaudeCode.Ready), ("4-ready", 3, On(RemoteState.Connected), ClaudeCode.Ready),
            ("4-setup", 3, On(setup), ClaudeCode.Ready), ("4-low-battery", 3, lowBattery, ClaudeCode.Ready), ("5", 4, Off(), ClaudeCode.Ready),
        })
            Both($"welcome-{name}", () =>
            {
                var view = new WelcomeView(new PanelActions(), () => { }, () => { }, () => { }, () => { }, step);
                view.Show(state, claude, Theme.Mint);
                return view;
            });
        Tray();
    }

    private static void Panel(string name, PanelState state, Theme theme) => Both(name, () => { var view = new PanelView(new PanelActions()); view.Show(state, theme); return view; });

    private static void Both(string name, Func<UIElement> make)
    {
        foreach (var dark in new[] { false, true })
        {
            var card = new Border { Child = make(), CornerRadius = new CornerRadius(14), UseLayoutRounding = true };
            Palette.Paint(card, dark);
            card.SetResourceReference(Border.BackgroundProperty, Palette.Window);
            card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            card.Arrange(new Rect(card.DesiredSize));
            card.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            card.UpdateLayout();
            Save($"{name}-{(dark ? "dark" : "light")}", card, card.RenderSize, 2);
        }
    }

    /// The icon by the clock, on light and dark taskbars, at the sizes Windows asks for and once large.
    private static void Tray()
    {
        var drawing = new DrawingVisual();
        using (var pen = drawing.RenderOpen())
            foreach (var dark in new[] { false, true })
            {
                double x = 10, y = dark ? 84 : 0;
                pen.DrawRectangle(dark ? Brushes.Black : Brushes.White, null, new Rect(0, y, 520, 84));
                foreach (var mood in new[] { Mood.Asleep, Mood.Ready, Mood.NeedsHelp })
                    foreach (var size in new[] { 16, 24, 32, 72 })
                    {
                        pen.DrawImage(TrayIcon.Render(mood, dark ? Colors.White : Colors.Black, size), new Rect(x, y + 6, size, size));
                        x += size + 6;
                    }
            }
        Save("tray", drawing, new Size(520, 168), 2);
    }

    private static void Save(string name, Visual visual, Size size, double scale)
    {
        var picture = new RenderTargetBitmap((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        picture.Render(visual);
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        var writer = new PngBitmapEncoder { Frames = { BitmapFrame.Create(picture) } };
        writer.Save(file);
    }
}
