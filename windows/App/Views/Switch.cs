using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PocketClaude;

/// An on/off switch. Flipping it only asks: it moves when the answer is yes.
sealed class Switch : ToggleButton
{
    private const double Travel = 22;
    public static readonly DependencyProperty OnColorProperty = DependencyProperty.Register(nameof(OnColor), typeof(Brush), typeof(Switch), new PropertyMetadata(Brushes.SeaGreen));
    private TranslateTransform? knob;

    public Brush OnColor { get => (Brush)GetValue(OnColorProperty); set => SetValue(OnColorProperty, value); }
    public event Action<bool>? Flipped;

    public Switch()
    {
        IsChecked = false;
        SetResourceReference(StyleProperty, "Switch");
    }

    protected override void OnToggle() => Flipped?.Invoke(IsChecked != true);

    public void Show(bool on)
    {
        if (IsChecked == on) return;
        IsChecked = on;
        Move(animated: true);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        knob = (GetTemplateChild("Knob") as UIElement)?.RenderTransform as TranslateTransform;
        if (knob?.IsFrozen == true && GetTemplateChild("Knob") is UIElement shape) shape.RenderTransform = knob = new TranslateTransform();
        Move(animated: false);
    }

    private void Move(bool animated)
    {
        if (knob == null) return;
        var end = IsChecked == true ? Travel : 0;
        if (animated && Motion.IsWelcome) knob.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(end, TimeSpan.FromSeconds(0.18)) { EasingFunction = Motion.EaseOut });
        else { knob.BeginAnimation(TranslateTransform.XProperty, null); knob.X = end; }
    }
}

static class Motion
{
    /// Pictures stand still.
    public static bool Off;
    public static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };

    /// False when Windows is told to show fewer animations, or when nobody can see the screen.
    public static bool IsWelcome => !Off && SystemParameters.ClientAreaAnimation && LidWatch.ScreenIsOn && LidWatch.IsClosed != true;
}
