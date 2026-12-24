using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace PocketClaude;

/// Owns the on/off state: the lid settings, the wish to stay awake and Remote Control always change together.
/// Everything here runs on the window's own thread.
sealed class PocketController
{
    private readonly SleepKeeper keeper = NewKeeper();
    private readonly AwakeRequest awake = new();
    private readonly AwakeWatch awakeWatch = new();
    private readonly HeatWatch heatWatch = new();
    private readonly RemoteControl remoteControl;
    private readonly DispatcherTimer monitor = new() { Interval = TimeSpan.FromSeconds(10) };
    private Task lastOperation = Task.CompletedTask;
    /// Held while on. Lid settings belong to the whole PC, so two people can't both borrow them.
    private Mutex? turn;
    /// When an agent last worked, or when the switch was flipped. UTC.
    private DateTime lastWork = DateTime.UtcNow;
    private PowerReading power = new() { Heat = Heat.Fine }; // until the first look
    private int batteryMisses;
    private bool isBusy, isChecking, keptAwake;
    private string? notice;

    public readonly Settings Settings = new(Places.SettingsFile);
    public bool IsOn { get; private set; }
    public ClaudeCode Claude { get; private set; } = ClaudeCode.Checking;
    public event Action? Changed;

    public PocketController()
    {
        remoteControl = new RemoteControl(() => Places.Claude, Places.Exe, _ => Tell());
        monitor.Tick += async (_, _) => await Check();
    }

    public static SleepKeeper NewKeeper() => new(new PowerPlans(), Places.BackupFile, PcAbilities.ThisPc.ModernStandby);

    public void Start()
    {
        // Nothing is on yet, so a leftover from before means that the PC lost power, or that everything was killed.
        if (keeper.OwesRestore)
            notice = RestoreNow() ? "I was closed without warning. I put your own lid settings back." : null;
        Refresh();
        monitor.Start();
        Tell();
        _ = LookAtHeat();
    }

    public PanelState PanelState => new()
    {
        IsOn = IsOn, IsBusy = isBusy, Remote = remoteControl.State, KeptAwake = keptAwake,
        Trust = AwakeWatch.TrustIn(PcAbilities.ThisPc.ModernStandby, power.OnBattery, Settings.StayedAwake(power.OnBattery)),
        BatteryPercent = power.BatteryPercent, OnBattery = power.OnBattery, MinimumBattery = Settings.MinimumBattery,
        TurnsOffWhenIdle = Settings.TurnsOffWhenIdle, CanTellHeat = power.Heat != Heat.Unknown, HasLid = PcAbilities.ThisPc.HasLid,
        FolderName = FolderName, HasFolder = Settings.Folder != null, Notice = notice,
    };

    public string FolderName => Settings.Folder is string folder ? NameOf(folder) : "Choose…";
    private static string NameOf(string folder) => Path.GetFileName(folder.TrimEnd('\\')) is { Length: > 0 } name ? name : folder;

    // MARK: What you can do

    public void TurnOn()
    {
        if (Settings.Folder == null) ChooseFolder();
        if (Settings.Folder == null) { Tell(); return; }
        _ = Enqueue(PerformOn);
    }

    /// `byItself` is true when nobody is at the PC to see it.
    public Task TurnOff(string? reason = null, bool byItself = false) => Enqueue(() => PerformOff(reason, byItself));

    /// For when the lid settings couldn't be put back earlier.
    public void RestoreSleep() => _ = Enqueue(async () =>
    {
        if (IsOn) return;
        notice = await Task.Run(RestoreNow) ? null : "Couldn't put your lid settings back.";
    });

    public void ChooseFolder()
    {
        if (IsOn || isBusy) return;
        if (FolderDialog.Choose(Settings.Folder) is not string folder) return;
        Settings.Folder = folder;
        Tell();
    }

    public void SetMinimumBattery(int percent) { Settings.MinimumBattery = percent; Tell(); _ = Check(); }
    /// Switching it on starts a fresh hour.
    public void SetTurnsOffWhenIdle(bool on) { Settings.TurnsOffWhenIdle = on; lastWork = DateTime.UtcNow; Tell(); }
    public void SetTheme(Theme theme) { Settings.Theme = theme; Tell(); }
    public void SetAppearance(Appearance appearance) { Settings.Appearance = appearance; Tell(); }

    public async Task CheckClaude()
    {
        if (Claude == ClaudeCode.Ready) return;
        Claude = await ClaudeCodes.Check(Places.Claude);
        Tell();
    }

    public void SignIn() => OpenSetup(SetupWindow.SignIn, Places.Home);
    public void FinishSetup() { if (Settings.Folder is string folder) OpenSetup(SetupWindow.Connect, folder); }

    private void OpenSetup(string what, string folder)
    {
        if (SetupWindow.Open(what, folder)) return;
        notice = "Couldn't open the window for Claude's questions.";
        Tell();
    }

    // MARK: On and off

    /// Runs operations one at a time, so a low-battery stop can't overlap turning on.
    private Task Enqueue(Func<Task> operation) => lastOperation = RunAfter(lastOperation, operation);

    private async Task RunAfter(Task previous, Func<Task> operation)
    {
        await previous;
        isBusy = true;
        Tell();
        // Anything left behind is put back by the next check, because the saved settings are still there.
        try { await operation(); }
        catch (Exception error) { notice = $"Something went wrong: {error.Message}"; }
        finally
        {
            Refresh();
            isBusy = false;
            Tell();
        }
    }

    private async Task PerformOn()
    {
        if (IsOn || Settings.Folder is not string folder) return;
        Refresh();
        if (Safety.ReasonToStop(power, Settings.MinimumBattery) is string reason) { notice = reason; return; }
        if (!Directory.Exists(folder)) { notice = $"The folder {NameOf(folder)} is missing. Choose another."; return; }
        if (!TakeTurn()) { notice = "Someone else on this PC is using Pocket Claude. Only one person can."; return; }
        if (await Task.Run(HoldAwake) is string problem)
        {
            awake.Release();
            await Task.Run(RestoreNow);
            GiveTurnBack();
            notice = $"Not turned on: {problem}";
            return;
        }
        notice = null;
        lastWork = DateTime.UtcNow;
        awakeWatch.Reset();
        LidWatch.WasClosed();
        IsOn = true;
        remoteControl.Start(folder);
    }

    /// Returns what went wrong. The order matters: whoever puts things back has to be ready before anything changes.
    private string? HoldAwake()
    {
        if (!RestoreNow()) return "your lid settings from last time aren't back yet.";
        Traces.PromiseRestore(true);
        if (!Guard.Start()) return "my helper didn't start. It puts your lid settings back if I crash.";
        switch (keeper.Hold())
        {
            case HoldResult.NotAllowed: return "a work or school rule on this PC decides what the lid does.";
            case HoldResult.CouldNotSave: return "I couldn't write down your own lid settings.";
            case HoldResult.CouldNotSet: return "Windows didn't let me change what the lid does.";
        }
        return awake.Hold() ? null : "Windows didn't allow it to stay awake.";
    }

    private async Task PerformOff(string? reason, bool byItself)
    {
        if (!IsOn) return;
        var own = keeper.OwnLidAction(power.OnBattery);
        await remoteControl.Stop();
        awake.Release();
        notice = await Task.Run(RestoreNow) ? reason : "Turned off, but your lid settings aren't back yet. Press the button below.";
        IsOn = false;
        GiveTurnBack();
        SleepIfLidClosed(own, byItself);
    }

    /// The lid closed long ago, so Windows won't act on it again by itself.
    private void SleepIfLidClosed(uint? own, bool byItself)
    {
        const uint doNothing = 0;
        if (LidWatch.IsClosed != true || keeper.OwesRestore) return;
        // Someone who works on a big screen with the lid closed, and flips the switch there, doesn't want to be cut off.
        if (own == doNothing && !byItself) return;
        Sleeper.SleepNow(own);
    }

    /// Puts the person's own settings back, and sends the helpers home once that worked.
    private bool RestoreNow()
    {
        if (!keeper.Restore()) return false;
        Traces.PromiseRestore(false);
        Guard.Stop();
        return true;
    }

    /// For when Windows shuts down or this app is about to crash. There is no time to wait for anything.
    public void PutBackAtOnce()
    {
        if (keeper.OwesRestore) RestoreNow();
    }

    /// False when another account on this PC has it on right now.
    private bool TakeTurn()
    {
        try
        {
            turn = new Mutex(false, @"Global\PocketClaude.On", out var free);
            if (free) return true;
            GiveTurnBack();
            return false;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or WaitHandleCannotBeOpenedException) { return false; }
    }

    private void GiveTurnBack() { turn?.Dispose(); turn = null; }

    // MARK: Watching

    public void Refresh()
    {
        var (percent, onBattery) = Battery.Read();
        // Right after waking up, Windows may not know the battery for a moment.
        batteryMisses = onBattery && percent == null ? batteryMisses + 1 : 0;
        if (batteryMisses is > 0 and < 3) percent = power.BatteryPercent;
        power = new PowerReading { BatteryPercent = percent, OnBattery = onBattery, LidClosed = LidWatch.IsClosed, Heat = power.Heat };
        keptAwake = IsOn ? awake.IsHeld && keeper.IsHeld() : keeper.OwesRestore;
    }

    private async Task LookAtHeat()
    {
        var hot = await Task.Run(HeatSensor.IsSlowedByHeat);
        power.Heat = heatWatch.Look(hot);
        Tell();
    }

    private async Task Check()
    {
        NoticeSleep();
        if (isChecking) return;
        isChecking = true;
        try
        {
            if (IsOn) awake.HoldAgain(); // Windows ends such wishes by itself sometimes, without telling
            if (IsOn) await LookAtHeat();
            Refresh();
            Tell();
            if (isBusy) return;
            // The lid may be closed with nobody looking, so keep trying.
            if (!IsOn && keeper.OwesRestore) { await Enqueue(RetryRestore); return; }
            if (!IsOn) return;
            // Without the guard, a crash would leave the lid settings changed.
            var guarded = await Task.Run(Guard.Start);
            // Another power plan has a lid setting of its own.
            if (IsOn && !isBusy && !keeper.KnowsActivePlan()) await Task.Run(keeper.Hold);
            if (!IsOn || isBusy) return;
            var reason = Safety.ReasonToStop(power, Settings.MinimumBattery) ?? await IdleReason() ?? (guarded ? null : "My helper is gone.");
            if (reason != null) await TurnOff($"Turned off automatically. {reason}", byItself: true);
        }
        finally { isChecking = false; }
    }

    private async Task RetryRestore()
    {
        if (IsOn || !await Task.Run(RestoreNow)) return;
        notice = null;
        SleepIfLidClosed(null, byItself: true);
    }

    /// Finds out if the PC slept although it shouldn't, and remembers it.
    private void NoticeSleep()
    {
        var lidWasClosed = LidWatch.WasClosed();
        if (!IsOn) { awakeWatch.Reset(); return; }
        var (news, onBattery) = awakeWatch.Look(TimeSpan.FromMilliseconds(Native.GetTickCount64()), lidWasClosed, power.OnBattery);
        if (news is AwakeNews.None or AwakeNews.SleptOpen) return;
        Settings.SetStayedAwake(onBattery, news == AwakeNews.StayedAwake);
        if (news != AwakeNews.FellAsleep) return;
        notice = $"Your PC fell asleep while the lid was closed. It woke up at {DateTime.Now:t}.";
    }

    private async Task<string?> IdleReason()
    {
        if (!Settings.TurnsOffWhenIdle) return null;
        var now = DateTime.UtcNow;
        var seen = await Task.Run(() => WorkWatch.LastWork(Places.Sessions, now, Places.Processes));
        if (seen > lastWork) lastWork = seen.Value;
        return WorkWatch.ReasonToStop(lastWork, now);
    }

    private void Tell() => Changed?.Invoke();
}
