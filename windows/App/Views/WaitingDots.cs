using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PocketClaude;

/// Three dots that light up one by one while something is loading.
/// They stop when nobody can see them, because a busy PC gets warm in a bag.
sealed class WaitingDots : StackPanel
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(0.35) };
    private int lit;

    public WaitingDots()
    {
        Orientation = Orientation.Horizontal;
        for (var i = 0; i < 3; i++) Children.Add(new Ellipse { Width = 4, Height = 4, Fill = Brushes.White, Margin = new Thickness(0, 0, i < 2 ? 2.5 : 0, 0) });
        timer.Tick += (_, _) => Step();
        IsVisibleChanged += (_, _) => { if (IsVisible) { Step(); timer.Start(); } else timer.Stop(); };
        Unloaded += (_, _) => timer.Stop();
    }

    private void Step()
    {
        var moves = Motion.IsWelcome && Window.GetWindow(this)?.WindowState != WindowState.Minimized;
        // Slower looks are enough to notice that somebody is back.
        timer.Interval = TimeSpan.FromSeconds(moves ? 0.35 : 5);
        lit = (lit + 1) % 3;
        for (var i = 0; i < 3; i++) Children[i].Opacity = !moves || i == lit ? 1 : 0.4;
    }
}
