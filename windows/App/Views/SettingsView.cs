using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PocketClaude;

sealed class SettingsView : UserControl
{
    private readonly PocketController controller;
    private readonly List<Action> updates = new();
    private readonly TextBlock loginText;
    private bool isShowing;

    public SettingsView(PocketController controller, Action showWelcome, Action remove)
    {
        this.controller = controller;
        var settings = controller.Settings;
        var folder = Make.Button("", controller.ChooseFolder);
        var folderText = Small("");
        updates.Add(() =>
        {
            var state = controller.PanelState;
            folder.IsEnabled = !state.IsOn && !state.IsBusy;
            folder.Content = new TextBlock { Text = state.FolderName, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 130 };
            AutomationProperties.SetName(folder, $"Claude works in {state.FolderName}");
            folderText.Text = folder.IsEnabled ? "The folder Claude opens when you use it from your phone." : "Turn the switch off to pick another folder.";
        });
        const string loginHint = "The switch stays off until you flip it.";
        loginText = Small(loginHint);
        var login = Toggle("Open when I log in", () => Traces.OpensAtLogin, on => loginText.Text = Traces.SetOpensAtLogin(on) ?? loginHint);

        Content = new Border
        {
            Width = 440, Padding = new Thickness(18),
            Child = Make.Column(10,
                Group(
                    Row("Theme", null, Swatches()),
                    Row("Appearance", null, Picker("Appearance", new[] { "Same as Windows", "Light", "Dark" }, () => (int)settings.Appearance, choice => controller.SetAppearance((Appearance)choice)))),
                Group(
                    Row("Turn off at low battery", Small("So your PC doesn't run empty in your bag."),
                        Picker("Turn off at low battery", Safety.BatteryChoices.Select(percent => $"{percent}%").ToArray(), () => Array.IndexOf(Safety.BatteryChoices, settings.MinimumBattery), choice => controller.SetMinimumBattery(Safety.BatteryChoices[choice]))),
                    Row("Turn off after an hour without work", Small("Saves battery when no Claude agent is working. You can only turn it on again at your PC."),
                        Toggle("Turn off after an hour without work", () => settings.TurnsOffWhenIdle, controller.SetTurnsOffWhenIdle)),
                    Row("Claude works in", folderText, folder)),
                Group(
                    Row("Open when I log in", loginText, login),
                    Row("Show the window when it opens", Small("When this is off, click the laptop by the clock."),
                        Toggle("Show the window when it opens", () => settings.ShowsWindowAtStart, on => settings.ShowsWindowAtStart = on))),
                Group(
                    Row("Welcome", Small("The setup steps from the first time you opened Pocket Claude."), Make.Button("Show", showWelcome, name: "Show the welcome")),
                    Row("Remove Pocket Claude", Small("Forgets your settings, so you can delete the app."), Make.Button("Remove…", remove, name: "Remove Pocket Claude")))),
        };
        Show();
    }

    public void Show()
    {
        isShowing = true;
        foreach (var update in updates) update();
        isShowing = false;
    }

    private static TextBlock Small(string text) => Make.Text(text, size: 12, color: Palette.Quiet);

    private static Border Group(params UIElement[] rows)
    {
        var column = new StackPanel();
        foreach (var row in rows)
        {
            if (column.Children.Count > 0)
            {
                var line = new Rectangle { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
                line.SetResourceReference(Shape.FillProperty, Palette.Line);
                column.Children.Add(line);
            }
            column.Children.Add(row);
        }
        return Make.Card(column, new Thickness(14, 12, 14, 12));
    }

    private static Grid Row(string title, TextBlock? text, FrameworkElement control)
    {
        control.VerticalAlignment = VerticalAlignment.Center;
        control.Margin = new Thickness(14, 0, 0, 0);
        var words = text == null ? Make.Column(0, Make.Text(title)) : Make.Column(2, Make.Text(title), text);
        words.VerticalAlignment = VerticalAlignment.Center;
        var row = Make.Line(null, words, control);
        row.MinHeight = 28;
        return row;
    }

    private Switch Toggle(string name, Func<bool> read, Action<bool> write)
    {
        var toggle = new Switch();
        AutomationProperties.SetName(toggle, name);
        toggle.Flipped += on => { write(on); Show(); };
        updates.Add(() =>
        {
            toggle.OnColor = Palette.Brush(LaptopColors.Of(Mood.Ready, controller.Settings.Theme).Bottom);
            toggle.Show(read());
        });
        return toggle;
    }

    private ComboBox Picker(string name, string[] choices, Func<int> read, Action<int> write)
    {
        var picker = new ComboBox { ItemsSource = choices, FontFamily = Make.Letters, FontSize = 14, MinWidth = 90 };
        picker.SetResourceReference(StyleProperty, "Picker");
        AutomationProperties.SetName(picker, name);
        picker.SelectionChanged += (_, _) => { if (!isShowing && picker.SelectedIndex >= 0) write(picker.SelectedIndex); };
        updates.Add(() => picker.SelectedIndex = read());
        return picker;
    }

    private StackPanel Swatches()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (Theme theme in Enum.GetValues(typeof(Theme)))
        {
            var colors = LaptopColors.Of(Mood.Ready, theme);
            var ring = new Ellipse { Width = 28, Height = 28, StrokeThickness = 2 };
            var dot = new Ellipse { Width = 20, Height = 20, Fill = new LinearGradientBrush(colors.Top, colors.Bottom, 90) };
            var button = Make.Button(new Grid { Children = { ring, dot } }, () => controller.SetTheme(theme), "QuietButton", theme.ToString());
            button.Padding = new Thickness(2);
            updates.Add(() =>
            {
                var chosen = controller.Settings.Theme == theme;
                if (chosen) ring.SetResourceReference(Shape.StrokeProperty, Palette.Text); else ring.Stroke = Brushes.Transparent;
                AutomationProperties.SetName(button, chosen ? $"{theme}, chosen" : theme.ToString());
            });
            row.Children.Add(button);
        }
        return row;
    }
}
