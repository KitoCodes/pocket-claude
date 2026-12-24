using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace PocketClaude;

/// Shown once, the first time Pocket Claude opens. Settings can open it again.
sealed class WelcomeView : UserControl
{
    public const int Steps = 5;
    private readonly PanelActions actions;
    private readonly Action signIn, getClaudeCode, report, finish;
    private readonly ContentControl page = new() { MinHeight = 430, Focusable = false };
    private readonly StackPanel dots = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button back, skip, next;
    private PanelState state = new();
    private ClaudeCode claude;
    private Theme theme;
    private string drawn = "";
    private PhoneSwitch? phoneSwitch;
    private Action showSwitchState = () => { };

    public int Step { get; private set; }
    /// It looks again every few seconds until Claude Code is ready, while its page is open.
    public bool WantsClaudeCheck => Step == 1 && claude != ClaudeCode.Ready;

    public WelcomeView(PanelActions actions, Action signIn, Action getClaudeCode, Action report, Action finish, int step = 0)
    {
        this.actions = actions;
        this.signIn = signIn;
        this.getClaudeCode = getClaudeCode;
        this.report = report;
        this.finish = finish;
        Step = step;
        back = Make.Button("Back", () => Move(-1));
        skip = Make.Button("Skip", finish, "QuietButton");
        skip.IsCancel = true;
        next = Make.Button("Continue", () => { if (Step == Steps - 1) finish(); else Move(1); });
        for (var i = 0; i < Steps; i++) dots.Children.Add(new Ellipse { Width = 7, Height = 7, Margin = new Thickness(i == 0 ? 0 : 7, 0, 0, 0) });
        AutomationProperties.SetName(dots, "Steps");
        var bar = new Grid { MinHeight = 34, Margin = new Thickness(0, 18, 0, 0), Children = { dots, Make.Line(back, new Border(), Make.Row(12, skip, next)) } };
        Content = new Border { Width = 480, Padding = new Thickness(26, 22, 26, 22), Child = Make.Column(0, page, bar) };
        Draw();
    }

    public void Show(PanelState newState, ClaudeCode newClaude, Theme newTheme)
    {
        (state, claude, theme) = (newState, newClaude, newTheme);
        Draw();
    }

    private void Move(int by)
    {
        Step += by;
        Draw();
        if (Motion.IsWelcome) page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.15)));
    }

    /// Rebuilds the page only when it would look different, so that a button keeps its focus.
    private void Draw()
    {
        var needs = NeedsSomething;
        var looks = $"{Step}|{claude}|{state.HasFolder}|{state.FolderName}|{state.IsOn}|{state.IsBusy}|{theme}";
        if (Step == 3) looks = "3";
        if (looks != drawn)
        {
            drawn = looks;
            page.Content = Step switch { 0 => Hello(), 1 => ClaudeCodePage(), 2 => FolderPage(), 3 => TurnOnPage(), _ => PhonePage() };
        }
        if (Step == 3) showSwitchState();
        back.ShowIf(Step > 0);
        skip.ShowIf(Step < Steps - 1);
        next.Content = Step == Steps - 1 ? "Done" : "Continue";
        // The page's own button comes before Continue until its job is done.
        next.IsDefault = !needs;
        next.SetResourceReference(StyleProperty, needs ? "PlainButton" : "MainButton");
        foreach (var (dot, index) in dots.Children.Cast<Ellipse>().Select((dot, index) => (dot, index)))
            dot.SetResourceReference(Shape.FillProperty, index == Step ? Palette.Text : Palette.Line);
        AutomationProperties.SetHelpText(dots, $"Step {Step + 1} of {Steps}");
    }

    private bool NeedsSomething => Step switch
    {
        1 => claude is ClaudeCode.Missing or ClaudeCode.SignedOut,
        2 => !state.HasFolder,
        3 => state.Fix != Fix.None,
        _ => false,
    };

    // MARK: Pages

    private UIElement Hello()
    {
        var laptop = new LaptopView(1.3) { Margin = new Thickness(0, 14, 0, 0) };
        laptop.Show(Mood.Ready, theme);
        var tell = Make.Button("Tell me how it went", report);
        tell.HorizontalAlignment = HorizontalAlignment.Left;
        var warning = Make.Card(Make.Line(Spaced(Make.Symbol("\uE7BA", 20, LaptopColors.Of(Mood.NeedsHelp).Bottom), 0, 0, 14, 0),
            Make.Column(8, Make.Column(2, Make.Text("New: not tested on a real Windows laptop yet", bold: true), Make.Text("Try it on a table before you trust it in a bag. Then tell me if it worked.", color: Palette.Quiet)), tell), null),
            new Thickness(16, 14, 16, 14), Palette.Note);
        return Make.Column(20, laptop, Title("Welcome to Pocket Claude", "Your PC stays awake in your bag.\nClaude answers on your phone."), warning, Centered("Four small steps, and you're ready."));
    }

    private UIElement ClaudeCodePage()
    {
        var installed = claude switch
        {
            ClaudeCode.Checking => ("Claude Code", "Looking for it…"),
            ClaudeCode.Missing => ("Claude Code isn't here yet", "Get it from Claude's own page, then come back."),
            _ => ("Claude Code is installed", "Nothing to do here."),
        };
        var signedIn = claude switch
        {
            ClaudeCode.Checking => ("Your Claude account", "Looking for it…"),
            ClaudeCode.Ready => ("You're signed in", "Nothing to do here."),
            _ => ("Sign in to Claude", "Use the same account as on your phone. You need a paid Claude plan."),
        };
        bool? there = claude == ClaudeCode.Checking ? null : claude != ClaudeCode.Missing;
        bool? ready = claude == ClaudeCode.Checking ? null : claude == ClaudeCode.Ready;
        var all = Make.Column(20, Title("First, Claude Code", "It's the helper that does the work on this PC."),
            Rows(Row(Mark(there), installed.Item1, installed.Item2), Row(Mark(ready), signedIn.Item1, signedIn.Item2)));
        if (claude == ClaudeCode.Missing) Add(all, Make.Button("Get Claude Code", getClaudeCode, "MainButton"));
        if (claude == ClaudeCode.SignedOut) Add(all, Make.Button("Sign In", signIn, "MainButton"));
        if (claude is ClaudeCode.Missing or ClaudeCode.SignedOut) Add(all, Centered("I'll notice by myself when it's done."));
        return all;
    }

    /// The shape tells the answer as well as the colour. null while it's still looking.
    private static TextBlock Mark(bool? done) => done switch
    {
        null => Make.Symbol("\uE9CE", 26),
        true => Make.Symbol("\uEC61", 26, LaptopColors.Of(Mood.Ready).Bottom),
        false => Make.Symbol("\uE7BA", 26, LaptopColors.Of(Mood.NeedsHelp).Bottom),
    };

    private UIElement FolderPage()
    {
        var choose = Make.Button(state.HasFolder ? "Pick Another Folder" : "Choose a Folder", actions.ChooseFolder, state.HasFolder ? "PlainButton" : "MainButton");
        choose.IsEnabled = !state.IsOn && !state.IsBusy;
        if (state.HasFolder) choose.HorizontalAlignment = HorizontalAlignment.Center;
        return Make.Column(20, Title("Pick a folder", "From your phone, Claude works in here."),
            Rows(
                Row(Make.Folder(26, Palette.Brush(LaptopColors.Of(Mood.Waking).Bottom)), state.HasFolder ? state.FolderName : "No folder yet",
                    state.IsOn ? "Turn the switch off to pick another one." : "You can change it later in Settings."),
                Row(Make.Symbol("\uE7BA", 26, LaptopColors.Of(Mood.NeedsHelp).Bottom), "Choose with care", "Claude can read and change what is inside. Pick one folder for your projects, not your whole PC.")),
            choose);
    }

    private UIElement TurnOnPage()
    {
        phoneSwitch = new PhoneSwitch(actions.SetOn);
        var fix = new FixButton(actions);
        var laptop = new LaptopView(0.36);
        var headline = Make.Text(bold: true);
        var advice = Make.Text(color: Palette.Quiet);
        showSwitchState = () =>
        {
            phoneSwitch.Show(state, theme);
            fix.Show(state);
            laptop.Show(state.Mood, theme);
            headline.Text = state.Headline;
            advice.Text = state.Notice ?? state.Advice;
        };
        var blue = LaptopColors.Of(Mood.Waking).Bottom;
        return Make.Column(18, Title("Flip the switch", "Windows doesn't ask for a password for this."),
            Rows(
                Row(Make.Symbol("\uE708", 24, blue), "What it changes", "While I'm on, closing the lid doesn't put your PC to sleep. When I turn off, your own lid setting comes back."),
                Row(Make.Symbol("\uE8BD", 24, blue), "Claude may ask you something", "A button then shows up here. Press it and answer in the new window. When Claude is ready, press Ctrl+C and close that window.")),
            Make.Column(12, phoneSwitch, Row(laptop, headline, advice), fix));
    }

    private UIElement PhonePage()
    {
        var moon = Make.Symbol("\uE708", 22, LaptopColors.Of(Mood.Asleep).Top);
        return Make.Column(20, Title("Now your phone", "Do this once. After that, just flip the switch."),
            Rows(
                Row(Number(1), "Get the Claude app", "Sign in with the same account as on this PC."),
                Row(Number(2), "Open Code, then Pocket Claude", "It shows up when the switch is on."),
                Row(Number(3), "Wait for the smile", "Then close the lid. Your PC needs internet, so turn on your phone's hotspot when you leave Wi-Fi.")),
            Spaced(Row(moon, "Turning it off", $"Flip the switch here. Or ask Claude on your phone to run \"start {OffLink.Link}\"."), 16, 0, 16, 0));
    }

    // MARK: Pieces

    private static StackPanel Title(string title, string text) =>
        Make.Column(6, Make.Text(title, size: 24, bold: true, align: TextAlignment.Center), Make.Text(text, size: 16, color: Palette.Quiet, align: TextAlignment.Center));

    private static TextBlock Centered(string text) => Make.Text(text, color: Palette.Quiet, align: TextAlignment.Center);
    private static Border Rows(params UIElement[] rows) => Make.Card(Make.Column(16, rows), new Thickness(16, 14, 16, 14));
    private static Grid Row(FrameworkElement picture, string title, string text) => Row(picture, Make.Text(title, bold: true), Make.Text(text, color: Palette.Quiet));

    /// A picture with a line of text and a quieter one under it.
    private static Grid Row(FrameworkElement picture, TextBlock title, TextBlock text)
    {
        var box = new Border { Width = 52, Child = picture, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        picture.HorizontalAlignment = HorizontalAlignment.Center;
        return Make.Line(box, Make.Column(2, title, text), null);
    }

    private static Border Number(int number)
    {
        var text = Make.Text(number.ToString(), bold: true, align: TextAlignment.Center);
        text.Foreground = System.Windows.Media.Brushes.White;
        return new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Palette.Brush(LaptopColors.Of(Mood.Ready).Bottom), Child = text };
    }

    private static void Add(StackPanel column, FrameworkElement last) { last.Margin = new Thickness(0, 16, 0, 0); column.Children.Add(last); }
    private static T Spaced<T>(T element, double left, double top, double right, double bottom) where T : FrameworkElement { element.Margin = new Thickness(left, top, right, bottom); return element; }
}
