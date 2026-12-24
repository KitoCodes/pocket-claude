using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace PocketClaude;

sealed class PanelActions
{
    public Action<bool> SetOn = _ => { };
    public Action FinishSetup = () => { }, RestoreSleep = () => { }, ChooseFolder = () => { }, OpenSettings = () => { }, Quit = () => { };
}

/// The one window that matters: is it on, and can I close the lid?
sealed class PanelView : UserControl
{
    private readonly LaptopView laptop = new();
    private readonly TextBlock headline = Make.Text(size: 20, bold: true, align: TextAlignment.Center);
    private readonly TextBlock advice = Make.Text(color: Palette.Quiet, align: TextAlignment.Center);
    private readonly TextBlock notice = Make.Text();
    private readonly TextBlock battery = Make.Text();
    private readonly TextBlock promise = Make.Text(size: 12, color: Palette.Quiet);
    private readonly TextBlock folderName = new() { TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 130 };
    private readonly Border noticeCard;
    private readonly PhoneSwitch phoneSwitch;
    private readonly FixButton fixButton;
    private readonly Button folder;
    private readonly Grid batteryLine;

    public PanelView(PanelActions actions)
    {
        AutomationProperties.SetLiveSetting(headline, AutomationLiveSetting.Polite);
        noticeCard = Make.Card(Make.Line(With(Make.Symbol("\uE946"), new Thickness(0, 0, 10, 0)), notice, null), new Thickness(12, 10, 12, 10), Palette.Note);
        phoneSwitch = new PhoneSwitch(actions.SetOn);
        fixButton = new FixButton(actions);
        folder = Make.Button(folderName, actions.ChooseFolder);
        batteryLine = Detail(Make.Symbol("\uE83F", 18), "Battery", battery);
        var foot = Make.Row(8, Make.Button(Make.Symbol("\uE713", 15, Palette.Text), actions.OpenSettings, name: "Settings"), Make.Button("Quit", actions.Quit));
        foot.Margin = new Thickness(12, 0, 0, 0);
        foot.VerticalAlignment = VerticalAlignment.Center;
        Content = new Border
        {
            Width = 340, Padding = new Thickness(18),
            Child = Make.Column(0, laptop, With(Make.Column(4, headline, advice), new Thickness(0, 14, 0, 0)), With(noticeCard, Gap), With(fixButton, Gap), With(phoneSwitch, Gap),
                With(Detail(Make.Folder(16), "Claude works in", folder), Gap), With(batteryLine, new Thickness(0, 8, 0, 0)), With(Make.Line(null, promise, foot), Gap)),
        };
    }

    private static readonly Thickness Gap = new(0, 16, 0, 0);
    private static T With<T>(T element, Thickness margin) where T : FrameworkElement { element.Margin = margin; return element; }

    private static Grid Detail(FrameworkElement picture, string name, FrameworkElement value)
    {
        picture.HorizontalAlignment = HorizontalAlignment.Center;
        var line = Make.Line(new Border { Width = 20, Margin = new Thickness(0, 0, 10, 0), Child = picture }, Make.Text(name), value);
        line.MinHeight = 24;
        return line;
    }

    public void Show(PanelState state, Theme theme)
    {
        laptop.Show(state.Mood, theme);
        headline.Text = state.Headline;
        advice.Text = state.Advice;
        noticeCard.ShowIf(state.Notice != null);
        notice.Text = state.Notice ?? "";
        phoneSwitch.Show(state, theme);
        fixButton.Show(state);
        folderName.Text = state.FolderName;
        folder.IsEnabled = !state.IsOn && !state.IsBusy;
        folder.ToolTip = state.IsOn ? "Turn me off to pick another folder" : "Pick another folder";
        ToolTipService.SetShowOnDisabled(folder, true);
        AutomationProperties.SetName(folder, $"Claude works in {state.FolderName}");
        batteryLine.ShowIf(state.BatteryText != null);
        battery.Text = state.BatteryText ?? "";
        promise.Text = state.Promise;
    }
}

/// The one switch. The panel and the welcome both show it.
sealed class PhoneSwitch : UserControl
{
    private readonly Switch flip = new();

    public PhoneSwitch(Action<bool> setOn)
    {
        const string words = "Use from my phone";
        AutomationProperties.SetName(flip, words);
        flip.Flipped += setOn;
        Content = Make.Card(Make.Line(null, Make.Text(words, size: 15, bold: true), flip), new Thickness(16, 14, 14, 14));
    }

    public void Show(PanelState state, Theme theme)
    {
        flip.OnColor = Palette.Brush(LaptopColors.Of(Mood.Ready, theme).Bottom);
        flip.IsEnabled = !state.IsBusy;
        flip.Show(state.IsOn);
    }
}

/// The one button that fixes what is wrong, when something is.
sealed class FixButton : UserControl
{
    private readonly Button button;
    private Fix fix;

    public FixButton(PanelActions actions)
    {
        button = Make.Button("", () => { if (fix == Fix.FinishSetup) actions.FinishSetup(); else actions.RestoreSleep(); }, "MainButton");
        Content = button;
        this.ShowIf(false);
    }

    public void Show(PanelState state)
    {
        fix = state.Fix;
        this.ShowIf(fix != Fix.None);
        button.Content = fix == Fix.FinishSetup ? "Help me set up" : "Let my PC sleep again";
    }
}
