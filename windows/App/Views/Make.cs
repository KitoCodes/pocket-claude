using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PocketClaude;

/// Short ways to make the pieces that every view uses.
static class Make
{
    public static readonly FontFamily Letters = new("Segoe UI"), Symbols = new("Segoe MDL2 Assets");

    public static TextBlock Text(string text = "", double size = 14, bool bold = false, string color = Palette.Text, TextAlignment align = TextAlignment.Left)
    {
        var block = new TextBlock
        {
            Text = text, FontFamily = Letters, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
            TextAlignment = align, VerticalAlignment = VerticalAlignment.Center,
        };
        block.SetResourceReference(TextBlock.ForegroundProperty, color);
        return block;
    }

    /// A picture from Windows' own symbol font. The words next to it say the same, so screen readers skip it.
    public static TextBlock Symbol(string character, double size = 16, string color = Palette.Quiet)
    {
        var symbol = Text(character, size, color: color, align: TextAlignment.Center);
        symbol.FontFamily = Symbols;
        symbol.TextWrapping = TextWrapping.NoWrap;
        return symbol;
    }

    public static TextBlock Symbol(string character, double size, Color color)
    {
        var symbol = Symbol(character, size);
        symbol.Foreground = Palette.Brush(color);
        return symbol;
    }

    public static Button Button(object content, Action click, string style = "PlainButton", string? name = null)
    {
        var button = new Button { Content = content, FontFamily = Letters, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        button.SetResourceReference(FrameworkElement.StyleProperty, style);
        button.Click += (_, _) => click();
        if (name != null) { AutomationProperties.SetName(button, name); button.ToolTip = name; }
        return button;
    }

    public static Border Card(UIElement content, Thickness padding, string color = Palette.Card)
    {
        var card = new Border { Child = content, Padding = padding, CornerRadius = new CornerRadius(12) };
        card.SetResourceReference(Border.BackgroundProperty, color);
        return card;
    }

    public static StackPanel Column(double gap, params UIElement[] parts) => Stack(new StackPanel(), new Thickness(0, gap, 0, 0), parts);
    public static StackPanel Row(double gap, params UIElement[] parts) => Stack(new StackPanel { Orientation = Orientation.Horizontal }, new Thickness(gap, 0, 0, 0), parts);

    private static StackPanel Stack(StackPanel panel, Thickness gap, UIElement[] parts)
    {
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0 && parts[i] is FrameworkElement part) part.Margin = new Thickness(part.Margin.Left + gap.Left, part.Margin.Top + gap.Top, part.Margin.Right, part.Margin.Bottom);
            panel.Children.Add(parts[i]);
        }
        return panel;
    }

    /// Something at the start, something that fills the middle, something at the end.
    public static Grid Line(FrameworkElement? start, FrameworkElement middle, FrameworkElement? end)
    {
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } } };
        void Add(FrameworkElement? part, int column) { if (part != null) { Grid.SetColumn(part, column); grid.Children.Add(part); } }
        Add(start, 0);
        Add(middle, 1);
        Add(end, 2);
        return grid;
    }

    public static void ShowIf(this UIElement element, bool visible) => element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
}
