using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PocketClaude;

/// The running app: its icon by the clock, and its windows.
sealed class PocketApp : Application
{
    private const string ReportPage = "https://github.com/KitoCodes/pocket-claude/issues/new/choose";
    private const string ClaudeCodeGuide = "https://code.claude.com/docs/en/setup";
    private readonly SingleCopy copy;
    private readonly PocketController controller = new();
    private TrayIcon? tray;
    private PanelWindow? window, settingsWindow, welcomeWindow;
    private Flyout? flyout;
    private PanelView? windowPanel, flyoutPanel;
    private SettingsView? settings;
    private WelcomeView? welcome;
    private bool isLeaving;

    public PocketApp(SingleCopy copy)
    {
        this.copy = copy;
        ShutdownMode = ShutdownMode.OnExplicitShutdown; // turning off matters more than closing windows
        AppDomain.CurrentDomain.UnhandledException += (_, _) => controller.PutBackAtOnce();
        SessionEnding += (_, _) => controller.PutBackAtOnce();
        SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(new Action(Redraw));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Traces.RegisterLink();
        LidWatch.Start();
        LidWatch.Changed += () => Dispatcher.BeginInvoke(new Action(() => { controller.Refresh(); Redraw(); }));
        tray = new TrayIcon(OpenFlyout, ShowMain, ShowSettings, () => _ = Quit());
        controller.Changed += Redraw;
        controller.Start();
        copy.Listen(
            () => Dispatcher.BeginInvoke(new Action(ShowMain)),
            () => Dispatcher.BeginInvoke(new Action(() => _ = TurnOffFromPhone())));
        if (!controller.Settings.WelcomeSeen) ShowWelcome(); else if (controller.Settings.ShowsWindowAtStart) ShowMain();
    }

    private async Task TurnOffFromPhone()
    {
        await Task.Delay(TimeSpan.FromSeconds(8)); // let Claude's reply reach the phone first
        await controller.TurnOff("Turned off from your phone.", byItself: true);
    }

    private async Task Quit()
    {
        if (isLeaving) return;
        isLeaving = true;
        await controller.TurnOff();
        tray?.Dispose();
        Shutdown();
    }

    // MARK: Windows

    private PanelActions Actions => new()
    {
        SetOn = on => { if (on) controller.TurnOn(); else _ = controller.TurnOff(); },
        FinishSetup = controller.FinishSetup,
        RestoreSleep = controller.RestoreSleep,
        ChooseFolder = controller.ChooseFolder,
        OpenSettings = ShowSettings,
        Quit = () => _ = Quit(),
    };

    /// Opening the app again brings its window up.
    private void ShowMain()
    {
        if (welcomeWindow != null) { welcomeWindow.Present(); return; }
        windowPanel ??= new PanelView(Actions);
        window ??= new PanelWindow("Pocket Claude", windowPanel);
        Redraw();
        window.Present();
    }

    private void OpenFlyout()
    {
        if (welcomeWindow != null) { welcomeWindow.Present(); return; }
        flyoutPanel ??= new PanelView(Actions);
        flyout ??= new Flyout(flyoutPanel);
        controller.Refresh();
        Redraw();
        flyout.Toggle();
    }

    private void ShowSettings()
    {
        settings ??= new SettingsView(controller, ShowWelcome, () => _ = RemoveTraces());
        settingsWindow ??= new PanelWindow("Pocket Claude Settings", settings);
        Redraw();
        settingsWindow.Present();
    }

    private void ShowWelcome()
    {
        if (welcomeWindow == null)
        {
            welcome = new WelcomeView(Actions, controller.SignIn, () => Open(ClaudeCodeGuide), () => Open(ReportPage), () => welcomeWindow?.Close());
            welcomeWindow = new PanelWindow("Welcome", welcome, closesForGood: true);
            welcomeWindow.Closed += (_, _) => WelcomeDone();
            var checking = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            checking.Tick += async (_, _) => { if (welcome?.WantsClaudeCheck == true) await controller.CheckClaude(); };
            welcomeWindow.Closed += (_, _) => checking.Stop();
            checking.Start();
            _ = controller.CheckClaude();
        }
        Redraw();
        welcomeWindow.Present();
    }

    /// Finishing, skipping and closing the welcome all end here.
    private void WelcomeDone()
    {
        welcomeWindow = null;
        welcome = null;
        if (isLeaving) return;
        controller.Settings.WelcomeSeen = true;
        ShowMain();
    }

    private async Task RemoveTraces()
    {
        var answer = MessageBox.Show("This turns Pocket Claude off, forgets your settings and closes the app. After that, delete the Pocket-Claude.exe file yourself.",
            "Remove Pocket Claude?", MessageBoxButton.OKCancel, MessageBoxImage.Question);
        if (answer != MessageBoxResult.OK || isLeaving) return;
        isLeaving = true;
        await controller.TurnOff();
        if (controller.PanelState.KeptAwake)
        {
            isLeaving = false; // the saved lid settings are still needed
            ShowMain();
            return;
        }
        Traces.RemoveAll();
        tray?.Dispose();
        Shutdown();
    }

    private static void Open(string page)
    {
        try { using (System.Diagnostics.Process.Start(page)) { } }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or System.IO.FileNotFoundException) { }
    }

    private void Redraw()
    {
        var state = controller.PanelState;
        var theme = controller.Settings.Theme;
        var dark = Palette.IsDark(controller.Settings.Appearance);
        tray?.Show(state);
        windowPanel?.Show(state, theme);
        flyoutPanel?.Show(state, theme);
        settings?.Show();
        welcome?.Show(state, controller.Claude, theme);
        foreach (var one in new Window?[] { window, settingsWindow, welcomeWindow, flyout }) if (one != null) Palette.Paint(one, dark);
    }
}
