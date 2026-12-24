using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;
using static PocketClaude.Program;

namespace PocketClaude;

/// The rules, one by one. Nothing here touches the PC, except a folder for temporary files.
static class RuleTests
{
    private static readonly string Temp = Path.Combine(Path.GetTempPath(), "pocket-tests-" + Guid.NewGuid().ToString("N"));

    public static void All()
    {
        Directory.CreateDirectory(Temp);
        try { Signals(); Tail(); SafetyRules(); Awake(); Links(); Panel(); Work(); Backup(); Keeper(); Paths(); SettingsFile(); }
        finally { Directory.Delete(Temp, true); }
    }

    private static void Signals()
    {
        Same(RemoteSignals.Detect("Enable Remote Control? (y/n)"), RemoteSignal.NeedsConsent, "consent");
        Same(RemoteSignals.Detect("Error: Workspace not trusted"), RemoteSignal.NeedsTrust, "trust");
        Same(RemoteSignals.Detect("You must be logged in to use Remote Control."), RemoteSignal.NeedsLogin, "login");
        Same(RemoteSignals.Detect("Remote Control requires a claude.ai subscription"), RemoteSignal.NeedsLogin, "subscription");
        Same(RemoteSignals.Detect("requires a full-scope login token"), RemoteSignal.NeedsLogin, "full scope");
        Same(RemoteSignals.Detect("already served by the Claude app"), RemoteSignal.ServedByClaudeApp, "served by the app");
        Same(RemoteSignals.Detect("open https://claude.ai/code/x"), RemoteSignal.Connected, "connected");
        Same(RemoteSignals.Detect("hello"), RemoteSignal.None, "nothing");
    }

    private static void Tail()
    {
        static void Add(OutputTail to, byte[] bytes) => to.Append(bytes, bytes.Length);
        var tail = new OutputTail();
        Same(tail.LastLine, null, "no output, no last line");
        Add(tail, Encoding.UTF8.GetBytes("https://claude.ai/code\n"));
        Add(tail, Encoding.UTF8.GetBytes(new string('x', 9000) + "\n\u001B[31mred words\u001B[0m\r\n\n"));
        Same(tail.Signal, RemoteSignal.Connected, "a signal stays after its text is gone");
        Same(tail.LastLine, "red words", "last line without colours");
        var split = new OutputTail();
        var letters = Encoding.UTF8.GetBytes("caf\u00e9");
        Add(split, letters.Take(4).ToArray());
        Add(split, letters.Skip(4).ToArray());
        Same(split.LastLine, "caf\u00e9", "a letter that came in two pieces");
        var halves = new OutputTail();
        Add(halves, Encoding.UTF8.GetBytes("https://claude"));
        Add(halves, Encoding.UTF8.GetBytes(".ai/code"));
        Same(halves.Signal, RemoteSignal.Connected, "a signal that came in two pieces");
    }

    private static void SafetyRules()
    {
        static PowerReading Reading(int? percent, bool onBattery, bool? closed = true, Heat heat = Heat.Fine) => new() { BatteryPercent = percent, OnBattery = onBattery, LidClosed = closed, Heat = heat };
        Same(Safety.ReasonToStop(Reading(16, true)), null, "16% is fine");
        Same(Safety.ReasonToStop(Reading(15, true)), "Battery is at 15%. Charge above 15% or plug in.", "15% stops");
        Same(Safety.ReasonToStop(Reading(5, false)), null, "plugged in is fine");
        Same(Safety.ReasonToStop(Reading(30, true), 30), "Battery is at 30%. Charge above 30% or plug in.", "own limit");
        Same(Safety.ReasonToStop(Reading(null, false)), null, "a PC without a battery");
        Same(Safety.ReasonToStop(Reading(null, true)), "I can't read the battery. Plug in.", "unknown battery stops");
        Same(Safety.ReasonToStop(Reading(90, true, true, Heat.TooHot)), "Your PC got too hot with the lid closed.", "too hot");
        Same(Safety.ReasonToStop(Reading(90, true, null, Heat.TooHot)), "Your PC got too hot with the lid closed.", "too hot, lid unknown");
        Same(Safety.ReasonToStop(Reading(90, true, false, Heat.TooHot)), null, "hot with an open lid is fine");
        Same(Safety.ReasonToStop(Reading(90, true, true, Heat.Unknown)), null, "unknown heat");
        foreach (var saved in new[] { 0, -5, 7, 100 }) Same(Safety.MinimumBattery(saved), 15, $"strange limit {saved}");
        foreach (var choice in Safety.BatteryChoices) Same(Safety.MinimumBattery(choice), choice, $"limit {choice}");
        Same(string.Join(" ", new[] { 0, 1, 2, 3, 4, 5, 50 }.Select(Retry.DelaySeconds)), "5 5 10 20 40 60 60", "waiting between tries");
        var heat = new HeatWatch();
        Same(string.Join(" ", new bool?[] { true, true, true, true, false, true, null, true }.Select(heat.Look)), "Fine Fine TooHot TooHot Fine Fine Unknown Fine", "heat has to stay");
    }

    private static void Awake()
    {
        static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);
        var watch = new AwakeWatch();
        Same(watch.Look(Seconds(0), true, true), (AwakeNews.None, true), "first look");
        for (var at = 10; at < 1200; at += 10) if (watch.Look(Seconds(at), true, true).News != AwakeNews.None) Check(false, $"too early, at {at}");
        Same(watch.Look(Seconds(1200), true, true), (AwakeNews.StayedAwake, true), "twenty minutes closed");
        Same(watch.Look(Seconds(1300), true, false), (AwakeNews.FellAsleep, true), "a gap belongs to the power before it");
        Same(watch.Look(Seconds(1400), false, false), (AwakeNews.SleptOpen, false), "a gap with an open lid");
        watch.Reset();
        Same(watch.Look(Seconds(9000), true, true), (AwakeNews.None, true), "a fresh start is no gap");
        watch.Look(Seconds(9010), true, false);
        Same(watch.Look(Seconds(10205), true, false).News, AwakeNews.FellAsleep, "a long gap");
        var changed = new AwakeWatch();
        for (var at = 0; at <= 1190; at += 10) changed.Look(Seconds(at), true, true);
        Same(changed.Look(Seconds(1200), true, false).News, AwakeNews.None, "unplugging starts a new twenty minutes");
        Same(AwakeWatch.TrustIn(true, true, null), Trust.Untested, "Modern Standby on battery needs proof");
        Same(AwakeWatch.TrustIn(true, false, null), Trust.Good, "Modern Standby plugged in");
        Same(AwakeWatch.TrustIn(false, true, null), Trust.Good, "an older laptop");
        Same(AwakeWatch.TrustIn(true, true, true), Trust.Good, "proven");
        Same(AwakeWatch.TrustIn(false, false, false), Trust.FellAsleep, "seen asleep");
    }

    private static void Links()
    {
        foreach (var good in new[] { "pocketclaude://off", "pocketclaude://off/", "PocketClaude://OFF" }) Check(OffLink.IsOff(good), good);
        foreach (var bad in new[] { null, "", "off", "pocketclaude://on", "pocketclaude://offf", "pocketclaude://off//", "pocketclaude://off?x=1", "pocketclaude://off#x", "pocketclaude:off", "pocketclaude://off --restore", " pocketclaude://off", "http://off", "pocketclaude://off/on" })
            Check(!OffLink.IsOff(bad), $"must be refused: {bad}");
    }

    private static void Panel()
    {
        static PanelState On(RemoteState remote) => new() { IsOn = true, KeptAwake = true, Remote = remote, BatteryPercent = 80, OnBattery = true };
        static void Is(PanelState state, Mood mood, string headline, Fix fix = Fix.None)
        {
            Same(state.Mood, mood, headline);
            Same(state.Headline, headline, "headline");
            Same(state.Fix, fix, $"button for {headline}");
        }
        Is(new PanelState(), Mood.Asleep, "Fast asleep");
        Is(new PanelState { KeptAwake = true }, Mood.NeedsHelp, "I can't fall asleep", Fix.RestoreSleep);
        Is(new PanelState { IsBusy = true, KeptAwake = true }, Mood.Waking, "One moment…");
        Is(On(RemoteState.Starting), Mood.Waking, "Getting ready…");
        Is(On(RemoteState.Connected), Mood.Ready, "Ready for your bag");
        Is(On(RemoteState.ServedByClaudeApp), Mood.Ready, "Ready for your bag");
        Is(On(RemoteState.Retrying("Oh.")), Mood.Waking, "Trying again…");
        Same(On(RemoteState.Retrying("Oh.")).Advice, "Oh. I'll keep trying.", "advice when trying again");
        Is(On(RemoteState.NeedsSetup("Sign in.")), Mood.NeedsHelp, "I need your help", Fix.FinishSetup);
        var state = On(RemoteState.Connected);
        state.KeptAwake = false;
        Is(state, Mood.NeedsHelp, "I might doze off");
        state.KeptAwake = true;
        state.Trust = Trust.Untested;
        Is(state, Mood.NeedsHelp, "Try me on a table first");
        state.Trust = Trust.FellAsleep;
        Is(state, Mood.NeedsHelp, "I might doze off");
        Check(state.Advice.Contains("plugged in"), "after sleeping on battery: plug in");
        state.OnBattery = false;
        Check(state.Advice.Contains("Keep the lid open"), "after sleeping plugged in: lid open");
        state.HasLid = false;
        Is(state, Mood.Ready, "Ready for your phone");
        Check(!state.Advice.Contains("close the lid"), "no lid, no advice to close it");
        // Nothing but a really kept-awake, connected PC may ever look ready.
        foreach (var on in new[] { false, true })
            foreach (var awake in new[] { false, true })
                foreach (var remote in new[] { RemoteState.Stopped, RemoteState.Starting, RemoteState.Connected, RemoteState.ServedByClaudeApp, RemoteState.Retrying(""), RemoteState.NeedsSetup("") })
                {
                    var ready = new PanelState { IsOn = on, KeptAwake = awake, Remote = remote }.Mood == Mood.Ready;
                    Same(ready, on && awake && remote.Kind is RemoteKind.Connected or RemoteKind.ServedByClaudeApp && on && awake, $"ready? {on} {awake} {remote}");
                }
        Same(new PanelState { BatteryPercent = 80 }.BatteryText, "80%, plugged in", "battery text");
        Same(new PanelState().BatteryText, null, "no battery, no text");
        Same(new PanelState().Promise, "I turn off by myself at 15% battery, after an hour without work, or if I get too hot in your bag.", "promise");
        Check(new PanelState { CanTellHeat = false }.Promise.EndsWith("This PC doesn't tell me when it gets too hot."), "no false promise about heat");
    }

    private static void Work()
    {
        var folder = Path.Combine(Temp, "sessions");
        var now = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);
        var start = now.AddHours(-5);
        DateTime? Last() => WorkWatch.LastWork(folder, now, pid => pid switch { 1 or 2 => (ProcessThere.Running, start), 3 => (ProcessThere.Running, null), _ => (ProcessThere.Gone, null) });
        static long Milliseconds(DateTime time) => (long)(time - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        void Only(string name, string text) { Directory.CreateDirectory(folder); foreach (var old in Directory.GetFiles(folder)) File.Delete(old); File.WriteAllText(Path.Combine(folder, name), text); }
        string Session(string status, DateTime updated, string more = "") => $"{{\"status\":\"{status}\",\"statusUpdatedAt\":{Milliseconds(updated)}{more}}}";
        var early = now.AddMinutes(-90);

        Same(Last(), now, "no folder: can't tell");
        Directory.CreateDirectory(folder);
        Same(Last(), null, "no agents");
        Only("1.json", Session("busy", early)); Same(Last(), now, "busy");
        foreach (var quiet in new[] { "idle", "waiting", "shell" }) { Only("1.json", Session(quiet, early)); Same(Last(), early, quiet); }
        Only("1.json", Session("dancing", early)); Same(Last(), now, "a status I don't know");
        Only("1.json", "{ half a fi"); Same(Last(), now, "a damaged file");
        Only("1.json", "{\"status\":\"idle\"}"); Same(Last(), now, "no time");
        Only("1.json", "{\"status\":\"idle\",\"statusUpdatedAt\":12}"); Same(Last(), now, "a strange time");
        Only("1.json", Session("idle", now.AddDays(1))); Same(Last(), now, "a time in the future");
        Only("9.json", Session("busy", now)); Same(Last(), null, "a crashed agent");
        Only("1.json", Session("busy", now, $",\"procStart\":\"{start.AddSeconds(1).ToFileTimeUtc()}\"")); Same(Last(), now, "the right process");
        Only("1.json", Session("busy", now, $",\"procStart\":\"{start.AddHours(-1).ToFileTimeUtc()}\"")); Same(Last(), null, "another program with the same number");
        Only("1.json", Session("busy", now, ",\"procStart\":\"yesterday\"")); Same(Last(), now, "a start I can't read");
        Only("3.json", Session("busy", now, ",\"procStart\":\"1\"")); Same(Last(), now, "a process that hides its start");
        Only("1.json", Session("busy", now, ",\"pidDomain\":\"linux:abc\"")); Same(Last(), null, "an agent inside WSL");
        Only("1.json", Session("busy", now, ",\"pidDomain\":\"win32:abc\"")); Same(Last(), now, "an agent in Windows");
        foreach (var other in new[] { "1.key", "notes.json", "1.bak.json" }) { Only(other, Session("busy", now)); Same(Last(), null, $"{other} is not read"); }
        Only("1.json", Session("idle", early)); File.WriteAllText(Path.Combine(folder, "2.json"), Session("idle", early.AddMinutes(20))); Same(Last(), early.AddMinutes(20), "the newest counts");
        Same(WorkWatch.ReasonToStop(now.AddMinutes(-59), now), null, "59 minutes");
        Same(WorkWatch.ReasonToStop(now.AddMinutes(-60), now), "No Claude agent worked for an hour.", "an hour");
    }

    private static void Backup()
    {
        var plan = Guid.NewGuid();
        var text = SleepBackup.Write(new[] { new SavedValue { Plan = plan, Setting = SleepSetting.SleepAfter, OnBattery = true, Value = uint.MaxValue } });
        var back = SleepBackup.Read(text);
        Check(back?.Count == 1 && back[0].IsFor(plan, SleepSetting.SleepAfter, true) && back[0].Value == uint.MaxValue, "saved values come back the same");
        foreach (var bad in new[] { null, "", "{}", "[]", "{\"values\":[]}", "{\"values\":[{}]}", text.Substring(0, text.Length / 2), text.Replace("SleepAfter", "Dance"), text.Replace("SleepAfter", "77"), text.Replace("4294967295", "-1") })
            Same(SleepBackup.Read(bad), null, $"damaged: {bad}");
    }

    private sealed class PretendPlans : IPowerPlans
    {
        public Guid Active = Guid.NewGuid();
        public readonly Dictionary<(Guid, SleepSetting, bool), uint> Values = new();
        public bool RefusesWrites, IgnoresWrites;
        public Access Access;
        public Action? BeforeWrite;
        public PretendPlans() => Add(Active, 1, 2, 900);
        public void Add(Guid plan, uint pluggedIn, uint battery, uint sleep) { Values[(plan, SleepSetting.LidClose, false)] = pluggedIn; Values[(plan, SleepSetting.LidClose, true)] = battery; Values[(plan, SleepSetting.SleepAfter, true)] = sleep; }
        public string Look(Guid plan) => $"{Values[(plan, SleepSetting.LidClose, false)]} {Values[(plan, SleepSetting.LidClose, true)]} {Values[(plan, SleepSetting.SleepAfter, true)]}";
        public Guid? ActivePlan() => Active;
        public bool Exists(Guid plan) => Values.Keys.Any(key => key.Item1 == plan);
        public uint? Read(Guid plan, SleepSetting setting, bool onBattery) => Values.TryGetValue((plan, setting, onBattery), out var value) ? value : null;
        public bool Write(Guid plan, SleepSetting setting, bool onBattery, uint value)
        {
            BeforeWrite?.Invoke();
            if (RefusesWrites) return false;
            if (!IgnoresWrites) Values[(plan, setting, onBattery)] = value;
            return true;
        }
        public bool Apply() => true;
        public Access MayChange(SleepSetting setting, bool onBattery) => Access;
    }

    private static void Keeper()
    {
        var file = Path.Combine(Temp, "keeper", "saved.json");
        SleepKeeper On(PretendPlans plans, bool sleepTimer = true) => new(plans, file, sleepTimer, "PocketTests." + Guid.NewGuid().ToString("N"));

        var plans = new PretendPlans();
        var keeper = On(plans);
        plans.BeforeWrite = () => Check(File.Exists(file), "saved before the first change");
        Same(keeper.Hold(), HoldResult.Held, "hold");
        plans.BeforeWrite = null;
        Same(plans.Look(plans.Active), "0 0 0", "held values");
        Check(keeper.IsHeld() && keeper.OwesRestore && keeper.KnowsActivePlan(), "held");
        Same(keeper.OwnLidAction(true), 2u, "own lid action on battery");
        Same(keeper.OwnLidAction(false), 1u, "own lid action plugged in");
        Same(keeper.Hold(), HoldResult.Held, "hold twice");
        Same(On(plans).Hold(), HoldResult.Held, "hold again after a crash");
        Check(On(plans).Restore() && !keeper.OwesRestore, "another copy puts it back");
        Same(plans.Look(plans.Active), "1 2 900", "the person's own values, even after holding three times");
        Check(keeper.Restore(), "nothing left to do");
        Check(!keeper.IsHeld(), "not held");

        Same(On(plans, sleepTimer: false).Hold(), HoldResult.Held, "hold without the timer");
        Same(plans.Look(plans.Active), "0 0 900", "the timer is left alone on older laptops");
        plans.Values[(plans.Active, SleepSetting.LidClose, true)] = 1;
        Check(!On(plans, sleepTimer: false).IsHeld(), "someone changed it back");
        On(plans).Restore();

        var first = plans.Active;
        var second = Guid.NewGuid();
        plans.Add(second, 3, 0, 60);
        keeper.Hold();
        plans.Active = second;
        Check(!keeper.KnowsActivePlan() && !keeper.IsHeld(), "a new plan is noticed");
        Same(keeper.Hold(), HoldResult.Held, "hold the new plan");
        Check(keeper.Restore(), "restore both plans");
        Same($"{plans.Look(first)}, {plans.Look(second)}", "1 2 900, 3 0 60", "both plans are back");

        keeper.Hold();
        foreach (var key in plans.Values.Keys.Where(key => key.Item1 == second).ToList()) plans.Values.Remove(key);
        plans.Active = first;
        Check(keeper.Restore(), "a deleted plan doesn't block");

        plans.Access = Access.RuleForbids;
        Same(keeper.Hold(), HoldResult.NotAllowed, "a rule forbids it");
        Check(!keeper.OwesRestore, "nothing to undo after a rule");
        plans.Access = Access.No;
        Same(keeper.Hold(), HoldResult.CouldNotSet, "this account may not");
        Check(!keeper.OwesRestore, "nothing to undo then either");
        plans.Access = Access.Yes;
        plans.IgnoresWrites = true;
        Same(keeper.Hold(), HoldResult.CouldNotSet, "Windows said yes but did nothing");
        plans.IgnoresWrites = false;
        plans.RefusesWrites = true;
        Same(keeper.Hold(), HoldResult.CouldNotSet, "Windows refused");
        Check(keeper.Restore() && !keeper.OwesRestore, "nothing changed, so nothing is owed");
        plans.RefusesWrites = false;
        keeper.Hold();
        plans.RefusesWrites = true;
        Check(!keeper.Restore() && keeper.OwesRestore, "a failed restore keeps the file");
        plans.RefusesWrites = false;
        Check(keeper.Restore(), "and works later");
        Same(plans.Look(first), "1 2 900", "nothing lost");

        keeper.Hold();
        File.WriteAllText(file, "{ half");
        Same(keeper.Hold(), HoldResult.CouldNotSave, "a damaged file is never overwritten");
        Check(keeper.Restore() && !keeper.OwesRestore, "restore without the file");
        Same($"{plans.Values[(first, SleepSetting.LidClose, false)]} {plans.Values[(first, SleepSetting.LidClose, true)]}", "1 1", "sleep is the safe answer");

        Directory.CreateDirectory(Path.Combine(Temp, "blocked", "saved.json"));
        plans = new PretendPlans();
        Same(new SleepKeeper(plans, Path.Combine(Temp, "blocked", "saved.json"), false, "PocketTests.Blocked").Hold(), HoldResult.CouldNotSave, "can't save");
        Same(plans.Look(plans.Active), "1 2 900", "nothing changes when saving fails");
    }

    private static void Paths()
    {
        var places = ClaudePaths.Candidates(@"C:\me", @"C:\me\roaming", @"C:\me\local", ClaudePaths.Split(@"""C:\tools"";;relative;\\server\share;C:\Users\me\AppData\Local\Microsoft\WindowsApps;C:\x\AnthropicClaude\bin;C:\npm")).ToList();
        Same(places[0], @"C:\me\.local\bin\claude.exe", "Claude's own installer first");
        Same(places[1], @"C:\me\roaming\npm\node_modules\@anthropic-ai\claude-code\bin\claude.exe", "then npm");
        Check(places.Contains(@"C:\tools\claude.exe") && places.Contains(@"C:\npm\node_modules\@anthropic-ai\claude-code\bin\claude.exe"), "then the PATH");
        Same(places.Count, 7, "no relative folders, no servers, no desktop app");
        var environment = new StringDictionary { ["CLAUDECODE"] = "1", ["Anthropic_Api_Key"] = "x", ["claude_config_dir"] = "x", ["HOME"] = "stays" };
        Places.Clean(environment);
        Check(!environment.Keys.Cast<string>().Any(Places.IsClaudes) && environment["HOME"] == "stays", "Claude's variables are dropped, others stay");
    }

    private static void SettingsFile()
    {
        var path = Path.Combine(Temp, "settings", "settings.json");
        var settings = new Settings(path);
        Check(settings.Folder == null && settings.MinimumBattery == 15 && settings.TurnsOffWhenIdle && settings.ShowsWindowAtStart && !settings.WelcomeSeen && settings.Theme == Theme.Mint && settings.StayedAwake(true) == null, "how it starts");
        settings.Folder = @"C:\My & Files";
        settings.MinimumBattery = 30;
        settings.TurnsOffWhenIdle = false;
        settings.Theme = Theme.Rose;
        settings.SetStayedAwake(true, false);
        var again = new Settings(path);
        Check(again.Folder == @"C:\My & Files" && again.MinimumBattery == 30 && !again.TurnsOffWhenIdle && again.Theme == Theme.Rose && again.StayedAwake(true) == false && again.StayedAwake(false) == null, "choices are kept");
        File.WriteAllText(path, "{\"minimumBattery\":1,\"theme\":\"17\",\"folder\":5,\"turnsOffWhenIdle\":\"no\"}");
        again = new Settings(path);
        Check(again.MinimumBattery == 15 && again.Theme == Theme.Mint && again.Folder == null && again.TurnsOffWhenIdle, "strange values are ignored");
        File.WriteAllText(path, "{ half");
        Same(new Settings(path).MinimumBattery, 15, "a damaged file");
    }
}
