using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;
using Microsoft.Win32;
using static PocketClaude.Program;

namespace PocketClaude;

/// Uses the real app the way a person does, on a PC that nobody needs. It changes the lid setting and the settings of
/// Pocket Claude, so don't run it on your own PC.
static class PcTests
{
    public static bool IsRunning { get; private set; }
    private const string Switch = "Use from my phone", Name = "Pocket Claude";
    private static readonly PowerPlans Plans = new();
    private static readonly string FakeFolder = Path.Combine(Places.Home, @".local\bin");
    private static readonly string Work = Path.Combine(Places.Home, "My & Projects");
    private static string exe = "", pictures = "", title = Name;

    public static void All(string app, string fakeClaude, string folder)
    {
        Prepare(app, folder);
        Directory.CreateDirectory(FakeFolder);
        File.Copy(fakeClaude, Path.Combine(FakeFolder, "claude.exe"), true);

        Turn("on and off with the switch", OnAndOff);
        Turn("the app is killed", () => Killed(process => process.Kill()));
        Turn("End process tree", () => Killed(process => Run("taskkill", $"/F /T /PID {process.Id}")));
        Turn("app and guard are killed, then the PC starts again", KilledWithGuard);
        Turn("app and guard are killed, then the app opens", KilledThenOpened);
        Turn("the first start", Welcome);
        Turn("settings", OpenSettings);
        if (!IsTaskbarCovered()) Turn("the icon by the clock", Tray);
        else Console.WriteLine("skipped: the icon by the clock. Something covers the taskbar, for example the setup screen of Windows.");
        Turn("links", Links);
        Turn("Quit", Quit);
        Turn("Windows shuts down", ShutDown);
        Turn("another power plan", AnotherPlan);
        Turn("the guard is killed", GuardKilled);
        Turn("what Claude can say", Answers);
        Turn("help with setup", Setup);
        Turn("a missing folder", MissingFolder);
        Turn("a second copy", SecondCopy);
    }

    public static void RealClaude(string app, string folder)
    {
        Prepare(app, folder);
        if (File.Exists(Path.Combine(FakeFolder, "claude.exe"))) File.Delete(Path.Combine(FakeFolder, "claude.exe"));
        Console.WriteLine($"Claude is at {Places.Claude}");
        Turn("the real Claude Code, signed out", () =>
        {
            Open();
            Flip();
            Shows("I need your help", 60);
            Shows("Press the button, then sign in to Claude.");
            Shot("real-signed-out");
            Flip();
            Shows("Fast asleep");
        });
    }

    private static void Prepare(string app, string folder)
    {
        IsRunning = true;
        exe = Path.GetFullPath(app);
        pictures = Path.GetFullPath(folder);
        Directory.CreateDirectory(pictures);
        Directory.CreateDirectory(Work);
        // These must not reach Claude.
        Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "not-a-real-key");
        Environment.SetEnvironmentVariable("CLAUDECODE", "1");
    }

    /// Every turn starts with a clean PC and an unusual lid setting, and ends with that same setting.
    private static void Turn(string name, Action test)
    {
        Console.WriteLine($"--- {name}");
        title = Name;
        foreach (var process in Processes("Pocket-Claude").Concat(Processes("claude"))) KillNow(process);
        if (Directory.Exists(Places.Support)) Directory.Delete(Places.Support, true);
        SafeFile.Write(Places.SettingsFile, $"{{\"folder\":{Json(Work)},\"welcomeSeen\":true}}");
        File.Delete(Path.Combine(FakeFolder, "log.txt"));
        Claude("connected");
        SetLid(1, 2);
        try { test(); }
        catch (Exception error) { Check(false, $"{name}: {error.Message}"); Shot("problem-" + Regex.Replace(name, "[^a-zA-Z]+", "-")); }
        Eventually(() => Lid() == "1 2", $"own lid setting is back at the end ({name})");
    }

    // MARK: The turns

    private static void OnAndOff()
    {
        Open();
        Shows("Fast asleep");
        Shot("window-off");
        Flip();
        Ready();
        Shot("window-ready");
        IsFullyOn();
        Console.WriteLine(Run("powercfg", "/requests"));
        Check(Run("powercfg", "/requests").Contains("Pocket-Claude"), "Windows lists the wish to stay awake");
        Same(Log().First(), $"run [remote-control --name Pocket Claude] in [{Work}] with 0 secrets", "how Claude starts");
        Flip();
        Shows("Fast asleep");
        IsFullyOff();
        Check(Log().Contains("said goodbye"), "Claude could say goodbye");
        Check(Processes("Pocket-Claude").Length == 1, "the app stays open, its helper is gone");
        Check(!Run("powercfg", "/requests").Contains("Pocket-Claude"), "the wish to stay awake is gone");
    }

    private static void Killed(Action<Process> kill)
    {
        TurnOn();
        using var app = App();
        Same(Lid(), "0 0", "lid setting before the kill");
        kill(app);
        IsFullyOff();
        Eventually(() => Processes("Pocket-Claude").Length == 0, "the guard leaves when it's done");
    }

    private static void KillBoth()
    {
        TurnOn();
        foreach (var process in Processes("Pocket-Claude")) KillNow(process);
        Thread.Sleep(3000);
        Same(Lid(), "0 0", "nobody was left to put it back");
        Check(File.Exists(Places.BackupFile), "but the saved values are there");
    }

    private static void KilledWithGuard()
    {
        KillBoth();
        // Windows runs this at the next sign-in.
        var command = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\RunOnce")?.GetValue(Name) as string;
        Same(command, $"\"{exe}\" --restore", "what Windows runs at sign-in");
        Run(exe, "--restore");
        IsFullyOff();
    }

    private static void KilledThenOpened()
    {
        KillBoth();
        Open();
        Shows("I was closed without warning. I put your own lid settings back.");
        Shot("window-after-power-cut");
        IsFullyOff();
        Flip();
        Ready();
        IsFullyOn();
        Flip();
        IsFullyOff();
    }

    private static void Welcome()
    {
        SafeFile.Write(Places.SettingsFile, $"{{\"folder\":{Json(Work)}}}");
        using (Process.Start(exe)) { }
        title = "Welcome";
        Shows("New: not tested on a real Windows laptop yet");
        Shot("welcome-1");
        foreach (var page in new[] { "You're signed in", "My & Projects", "Fast asleep" }) { Press("Continue"); Shows(page); }
        Flip();
        Ready();
        IsFullyOn();
        Shot("welcome-4");
        Press("Continue");
        Shows("Wait for the smile");
        Press("Done");
        title = Name;
        Ready();
        Check(new Settings(Places.SettingsFile).WelcomeSeen, "the welcome won't come again");
        Flip();
        IsFullyOff();
    }

    private static void OpenSettings()
    {
        Open();
        Press("Settings");
        title = "Pocket Claude Settings";
        Shows("Turn off after an hour without work");
        string? Login() => Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")?.GetValue(Name) as string;
        Same(Login(), null, "it doesn't open at login by itself");
        Flip("Open when I log in");
        Eventually(() => Login() == $"\"{exe}\"", "opens at login when asked");
        Flip("Open when I log in");
        Eventually(() => Login() == null, "and stops when asked");
        Press("Rose");
        Eventually(() => new Settings(Places.SettingsFile).Theme == Theme.Rose, "a theme is kept");
        Shot("settings");
        title = Name;
    }

    /// Some of GitHub's PCs still show Windows' own setup screen, and it covers the taskbar. Then nobody can click an icon there.
    private static bool IsTaskbarCovered()
    {
        var place = new ScreenPoint { X = GetSystemMetrics(0) / 2, Y = GetSystemMetrics(1) - 4 };
        const uint topWindow = 2;
        var name = new System.Text.StringBuilder(256);
        GetClassName(GetAncestor(WindowFromPoint(place), topWindow), name, name.Capacity);
        Console.WriteLine($"in front at the bottom of the screen: {name}");
        return name.ToString() != "Shell_TrayWnd";
    }

    /// Clicks with a real mouse, because that is how people open it every day.
    private static void Tray()
    {
        Open();
        ((WindowPattern)Window()!.GetCurrentPattern(WindowPattern.Pattern)).Close();
        Eventually(() => Window() == null, "closing the window hides it");
        AutomationElement? Icon() => AutomationElement.RootElement.FindAll(TreeScope.Children, Condition.TrueCondition).Cast<AutomationElement>()
            .Where(window => window.Current.ClassName is "Shell_TrayWnd" or "TopLevelWindowForOverflowXamlIsland" or "NotifyIconOverflowWindow")
            .SelectMany(window => window.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)).Cast<AutomationElement>())
            .FirstOrDefault(button => button.Current.Name.StartsWith("Pocket Claude: ") && !button.Current.BoundingRectangle.IsEmpty);
        if (Icon() == null)
        {
            var arrow = AutomationElement.RootElement.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Show Hidden Icons"));
            if (arrow != null) MouseClick(arrow);
        }
        Eventually(() => Icon() != null, "the icon is by the clock");
        Same(Icon()!.Current.Name, "Pocket Claude: Fast asleep", "it says how it is");
        MouseClick(Icon()!);
        Shows("Fast asleep");
        Shot("flyout");
        Flip();
        Ready();
        Shot("flyout-ready");
        Flip();
        IsFullyOff();
    }

    private static void MouseClick(AutomationElement on)
    {
        var place = on.Current.BoundingRectangle;
        SetCursorPos((int)(place.X + place.Width / 2), (int)(place.Y + place.Height / 2));
        Thread.Sleep(300);
        const uint down = 2, up = 4;
        mouse_event(down, 0, 0, 0, IntPtr.Zero);
        mouse_event(up, 0, 0, 0, IntPtr.Zero);
        Thread.Sleep(700);
    }

    private static void Links()
    {
        TurnOn();
        foreach (var bad in new[] { "pocketclaude://on", "pocketclaude://offf", "pocketclaude://off?now=1", "pocketclaude://quit", "pocketclaude://off/%22%20--restore", "pocketclaude:" }) Click(bad);
        foreach (var bad in new[] { "--link", "--link pocketclaude://off --restore", "--link --restore", "--nonsense", "pocketclaude://off" }) Run(exe, bad);
        Thread.Sleep(12_000);
        Ready();
        IsFullyOn();
        Check(Lid() == "0 0", "no other link does anything");
        foreach (var (shell, command) in new[] { ("cmd", $"/c start {OffLink.Link}"), ("powershell", $"-NoProfile -Command start {OffLink.Link}"), (@"C:\Program Files\Git\bin\bash.exe", $"-c \"start {OffLink.Link}\"") })
        {
            if (shell.Contains(@"\") && !File.Exists(shell)) { Console.WriteLine($"skipped: no {shell}"); continue; }
            Ready();
            Run(shell, command);
            Thread.Sleep(3000);
            Check(Lid() == "0 0", "waits, so that Claude's answer reaches the phone");
            Shows("Turned off from your phone.");
            Console.WriteLine($"       with {shell} {command}");
            IsFullyOff();
            Flip();
        }
        Ready();
        Flip();
        IsFullyOff();
        Click(OffLink.Link);
        Thread.Sleep(9000);
        Shows("Fast asleep");
        using (var app = App()) KillNow(app);
        Click(OffLink.Link);
        Thread.Sleep(3000);
        Same(Processes("Pocket-Claude").Length, 0, "the link never opens the app");
    }

    private static void Quit()
    {
        TurnOn();
        Press("Quit");
        IsFullyOff();
        Eventually(() => Processes("Pocket-Claude").Length == 0, "closed");
    }

    private static void ShutDown()
    {
        TurnOn();
        using var app = App();
        const uint queryEnd = 0x11, end = 0x16;
        foreach (var window in Windows(app.Id)) SendMessageTimeout(window, queryEnd, IntPtr.Zero, IntPtr.Zero, 0, 5000, out _);
        Same(Lid(), "1 2", "back before Windows goes on");
        foreach (var window in Windows(app.Id)) SendMessageTimeout(window, end, new IntPtr(1), IntPtr.Zero, 0, 5000, out _);
        IsFullyOff();
    }

    private static void AnotherPlan()
    {
        var old = Plans.ActivePlan()!.Value;
        var other = Guid.Parse(Regex.Match(Run("powercfg", $"/duplicatescheme {old}"), "[0-9a-f-]{36}").Value);
        foreach (var onBattery in new[] { false, true }) Plans.Write(other, SleepSetting.LidClose, onBattery, 3);
        TurnOn();
        Run("powercfg", $"/setactive {other}");
        Eventually(() => Lid() == "0 0", "the new plan is held too", 30);
        Flip();
        IsFullyOff();
        Same(Lid(), "3 3", "the new plan's own values");
        Run("powercfg", $"/setactive {old}");
        Same(Lid(), "1 2", "the old plan's own values");
        using (var app = App()) KillNow(app);
        Run("powercfg", $"/delete {other}");
    }

    private static void GuardKilled()
    {
        TurnOn();
        using var app = App();
        var guard = Processes("Pocket-Claude").Single(process => process.Id != app.Id);
        KillNow(guard);
        Eventually(() => Processes("Pocket-Claude").Any(process => process.Id != app.Id && process.Id != guard.Id), "a new guard comes", 30);
        Thread.Sleep(2000);
        KillNow(app);
        IsFullyOff();
    }

    private static void Answers()
    {
        Claude("trust");
        Open();
        Flip();
        Shows("I need your help");
        Shows("Press the button, then type y to trust this folder.");
        Shot("window-trust");
        Claude("login");
        Shows("Press the button, then sign in to Claude.");
        Claude("consent");
        Shows("Press the button, then type y and press Enter.");
        Claude("app");
        Shows("Ready for your phone");
        Shows("The Claude app on this PC is answering your phone. Keep it open.");
        Claude("broken");
        Shows("The sky fell down I'll keep trying.", 90);
        Claude("crash");
        Shows("Connection dropped. I'll keep trying.", 90);
        Shot("window-dropped");
        Claude("connected");
        Shows("Ready for your phone", 90);
        Check(Log().Count(line => line.StartsWith("run")) >= 7, "started again every time");
        IsFullyOn();
        Flip();
        IsFullyOff();
    }

    private static void Setup()
    {
        Claude("consent");
        Open();
        Flip();
        Shows("I need your help");
        Press("Help me set up");
        Eventually(() => Log().Contains($"run [remote-control] in [{Work}] with 0 secrets"), "Claude's questions open in the right folder");
        Thread.Sleep(1500);
        Shot("setup-window");
        Flip();
        Shows("Fast asleep");
        IsFullyOff();
    }

    private static void MissingFolder()
    {
        SafeFile.Write(Places.SettingsFile, "{\"folder\":\"C:\\\\gone\",\"welcomeSeen\":true}");
        Open();
        Flip();
        Shows("The folder gone is missing. Choose another.");
        IsFullyOff();
    }

    private static void SecondCopy()
    {
        TurnOn();
        using (var second = Process.Start(exe)) Check(second.WaitForExit(15_000), "a second start of the same file ends");
        var copy = Path.Combine(Path.GetTempPath(), "Pocket-Claude-copy.exe");
        File.Copy(exe, copy, true);
        using (var other = Process.Start(copy))
        {
            Eventually(() => Find(AutomationElement.RootElement, "Another Pocket Claude is already open") != null, "a copy in another place says so");
            Shot("second-copy");
            KillNow(other);
        }
        Ready();
        Flip();
        IsFullyOff();
    }

    // MARK: Things to check

    private static void TurnOn() { Open(); Flip(); Ready(); IsFullyOn(); }
    /// The test PC has no lid. With one, it would say "Ready for your bag".
    private static void Ready() => Shows(PcAbilities.ThisPc.HasLid ? "Ready for your bag" : "Ready for your phone");

    private static void IsFullyOn()
    {
        Same(Lid(), "0 0", "closing the lid does nothing");
        var saved = SleepBackup.Read(SafeFile.Read(Places.BackupFile));
        Check(saved != null && saved.Any(one => one.IsFor(Plans.ActivePlan()!.Value, SleepSetting.LidClose, false) && one.Value == 1) && saved.Any(one => one.IsFor(Plans.ActivePlan()!.Value, SleepSetting.LidClose, true) && one.Value == 2), "the own values are saved");
        Same(Processes("Pocket-Claude").Length, 2, "the app and its guard run");
        Check(Processes("claude").Length >= 2, "Claude and its child run");
    }

    private static void IsFullyOff()
    {
        Eventually(() => !File.Exists(Places.BackupFile), "nothing is owed");
        Eventually(() => Lid() != "0 0", "the lid setting is back");
        Eventually(() => Processes("claude").Length == 0, "Claude and everything it started is gone");
        Eventually(() => Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\RunOnce")?.GetValue(Name) == null, "nothing waits for the next sign-in");
    }

    private static string Lid()
    {
        var plan = Plans.ActivePlan()!.Value;
        return $"{Plans.Read(plan, SleepSetting.LidClose, false)} {Plans.Read(plan, SleepSetting.LidClose, true)}";
    }

    private static void SetLid(uint pluggedIn, uint battery)
    {
        var plan = Plans.ActivePlan()!.Value;
        Plans.Write(plan, SleepSetting.LidClose, false, pluggedIn);
        Plans.Write(plan, SleepSetting.LidClose, true, battery);
        Plans.Apply();
    }

    private static void Eventually(Func<bool> good, string what, int seconds = 25)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed.TotalSeconds < seconds)
        {
            try { if (good()) { Check(true, what); return; } } catch (Exception error) when (error is IOException or ElementNotAvailableException or InvalidOperationException) { }
            Thread.Sleep(200);
        }
        Check(false, what);
    }

    // MARK: Using the app like a person

    private static void Open()
    {
        using (Process.Start(exe)) { }
        Eventually(() => Window() != null, "the window opens");
    }

    private static AutomationElement? Window() => AutomationElement.RootElement.FindFirst(TreeScope.Children, new AndCondition(
        new PropertyCondition(AutomationElement.NameProperty, title), new PropertyCondition(AutomationElement.ProcessIdProperty, App().Id)));

    private static AutomationElement? Find(AutomationElement within, string name) => within.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name));

    private static AutomationElement Wait(string name)
    {
        AutomationElement? found = null;
        var button = new AndCondition(new PropertyCondition(AutomationElement.NameProperty, name), new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
        for (var i = 0; i < 100 && found?.Current.IsEnabled != true; i++) { found = Window()?.FindFirst(TreeScope.Descendants, button); Thread.Sleep(100); }
        return found ?? throw new InvalidOperationException($"I can't find [{name}]");
    }

    private static void Flip(string name = Switch) => ((TogglePattern)Wait(name).GetCurrentPattern(TogglePattern.Pattern)).Toggle();
    private static void Press(string name) => ((InvokePattern)Wait(name).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    private static void Shows(string text, int seconds = 25) => Eventually(() => Window() is AutomationElement window && Find(window, text) != null, $"it says: {text}", seconds);

    private static void Click(string link)
    {
        try { using (Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })) { } }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private static void Shot(string name)
    {
        Thread.Sleep(700);
        var size = System.Windows.SystemParameters.PrimaryScreenWidth;
        using var bitmap = new Bitmap((int)size, (int)System.Windows.SystemParameters.PrimaryScreenHeight);
        try
        {
            using (var graphics = Graphics.FromImage(bitmap)) graphics.CopyFromScreen(0, 0, 0, 0, bitmap.Size);
            bitmap.Save(Path.Combine(pictures, name + ".png"));
        }
        catch (System.ComponentModel.Win32Exception error) { Console.WriteLine($"no picture of {name}: {error.Message}"); }
    }

    // MARK: Small helpers

    /// The app itself, not its guard: the one that was started without extra words.
    private static Process App()
    {
        var all = Processes("Pocket-Claude");
        return all.OrderBy(process => process.StartTime).FirstOrDefault() ?? throw new InvalidOperationException("Pocket Claude isn't running");
    }

    private static Process[] Processes(string name) => Process.GetProcessesByName(name).Where(process => !process.HasExited).ToArray();

    private static void KillNow(Process process)
    {
        try { process.Kill(); process.WaitForExit(5000); } catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }

    private static string Run(string program, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(program, arguments) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
        var output = new StringBuilder();
        process.OutputDataReceived += (_, line) => { lock (output) output.AppendLine(line.Data); };
        process.ErrorDataReceived += (_, line) => { lock (output) output.AppendLine(line.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (!process.WaitForExit(20_000)) { KillNow(process); Check(false, $"{program} {arguments} never ended"); }
        Thread.Sleep(200);
        lock (output) return output.ToString();
    }

    private static void Claude(string behaviour) { if (Directory.Exists(FakeFolder)) File.WriteAllText(Path.Combine(FakeFolder, "behaviour.txt"), behaviour); }
    private static string[] Log() { try { return File.ReadAllLines(Path.Combine(FakeFolder, "log.txt")); } catch (IOException) { return new string[0]; } }
    private static string Json(string text) => new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(text);

    private struct ScreenPoint { public int X, Y; }
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int what);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(ScreenPoint place);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint which);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int size);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint what, int x, int y, int more, IntPtr extra);
    private delegate bool WindowFound(IntPtr window, IntPtr extra);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowFound found, IntPtr extra);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out int process);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wide, IntPtr narrow, uint flags, uint wait, out IntPtr answer);

    private static List<IntPtr> Windows(int process)
    {
        var all = new List<IntPtr>();
        EnumWindows((window, _) => { GetWindowThreadProcessId(window, out var owner); if (owner == process) all.Add(window); return true; }, IntPtr.Zero);
        return all;
    }
}
