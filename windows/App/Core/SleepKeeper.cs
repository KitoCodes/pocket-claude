using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace PocketClaude;

/// The part of Windows that holds the lid and sleep settings.
interface IPowerPlans
{
    Guid? ActivePlan();
    bool Exists(Guid plan);
    uint? Read(Guid plan, SleepSetting setting, bool onBattery);
    bool Write(Guid plan, SleepSetting setting, bool onBattery, uint value);
    /// Makes Windows use what was written.
    bool Apply();
    Access MayChange(SleepSetting setting, bool onBattery);
}

/// RuleForbids is a rule from work or school. No is everything else, for example an account without the right to.
enum Access { Yes, RuleForbids, No }

enum HoldResult { Held, NotAllowed, CouldNotSave, CouldNotSet }

/// Borrows the lid settings, and gives them back.
///
/// The person's own values go to disk before anything changes, and that file stays until the values are
/// back and read back. So whoever comes next, this app, its guard or the next start, can finish the job.
sealed class SleepKeeper
{
    /// "Do nothing" for the lid, and "never" for the sleep timer.
    private const uint Awake = 0;
    /// What Windows does by itself when the lid closes: sleep.
    private const uint LidSleeps = 1;

    private readonly IPowerPlans plans;
    private readonly string file;
    private readonly string mutexName;
    private readonly List<(SleepSetting Setting, bool OnBattery)> borrowed;

    /// On a Modern Standby laptop, Windows ignores wishes to stay awake five minutes after the sleep timer on battery.
    /// So there the timer has to wait too.
    public SleepKeeper(IPowerPlans plans, string file, bool holdsSleepTimer, string mutexName = @"Local\PocketClaude.Sleep")
    {
        this.plans = plans;
        this.file = file;
        this.mutexName = mutexName;
        borrowed = new List<(SleepSetting, bool)> { (SleepSetting.LidClose, false), (SleepSetting.LidClose, true) };
        if (holdsSleepTimer) borrowed.Add((SleepSetting.SleepAfter, true));
    }

    /// The person's values are still on disk, so Windows may still have ours.
    public bool OwesRestore => File.Exists(file);

    /// What the person's own setting does when the lid closes, or null when it isn't borrowed.
    public uint? OwnLidAction(bool onBattery)
    {
        var plan = plans.ActivePlan();
        return Saved()?.Find(one => plan is Guid active && one.IsFor(active, SleepSetting.LidClose, onBattery))?.Value;
    }

    public HoldResult Hold() => Alone(() =>
    {
        if (plans.ActivePlan() is not Guid plan) return HoldResult.CouldNotSet;
        var access = borrowed.Select(one => plans.MayChange(one.Setting, one.OnBattery)).ToList();
        if (access.Contains(Access.RuleForbids)) return HoldResult.NotAllowed;
        if (access.Contains(Access.No)) return HoldResult.CouldNotSet;

        var saved = new List<SavedValue>();
        if (OwesRestore)
        {
            if (Saved() is not List<SavedValue> earlier) return HoldResult.CouldNotSave;
            saved = earlier;
        }
        // Only values that aren't saved yet. What is saved is the person's own, and what Windows has now may be ours.
        var missing = borrowed.Where(one => !saved.Any(old => old.IsFor(plan, one.Setting, one.OnBattery))).ToList();
        foreach (var (setting, onBattery) in missing)
        {
            if (plans.Read(plan, setting, onBattery) is not uint value) return HoldResult.CouldNotSet;
            saved.Add(new SavedValue { Plan = plan, Setting = setting, OnBattery = onBattery, Value = value });
        }
        if (missing.Count > 0)
        {
            var text = SleepBackup.Write(saved);
            try { SafeFile.Write(file, text); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return HoldResult.CouldNotSave; }
            if (SafeFile.Read(file) != text) return HoldResult.CouldNotSave;
        }
        var written = borrowed.All(one => plans.Write(plan, one.Setting, one.OnBattery, Awake));
        return written && plans.Apply() && IsHeldNow(plan) ? HoldResult.Held : HoldResult.CouldNotSet;
    });

    /// True only when Windows itself says so, for the power plan in use right now.
    public bool IsHeld() => OwesRestore && plans.ActivePlan() is Guid plan && IsHeldNow(plan);

    /// False after the person, or the PC's maker, switched to another power plan. That plan has a lid setting of its own.
    public bool KnowsActivePlan() =>
        plans.ActivePlan() is not Guid plan || Saved()?.Any(one => one.Plan == plan) == true;

    private bool IsHeldNow(Guid plan) => borrowed.All(one => plans.Read(plan, one.Setting, one.OnBattery) == Awake);

    /// Puts back exactly what was there. Returns false when that didn't work, and then the file stays for the next try.
    public bool Restore() => Alone(() =>
    {
        if (!OwesRestore) return true;
        if (Saved() is not List<SavedValue> saved) return RestoreWithoutBackup();
        var there = saved.Where(one => plans.Exists(one.Plan)).ToList(); // a deleted plan has nothing to put back
        bool IsBack(SavedValue one) => plans.Read(one.Plan, one.Setting, one.OnBattery) == one.Value;
        // What never changed doesn't need writing. Where Windows refused the change, it would refuse this too.
        var changed = there.Where(one => !IsBack(one)).ToList();
        foreach (var one in changed) plans.Write(one.Plan, one.Setting, one.OnBattery, one.Value);
        var applied = plans.Apply();
        return there.All(IsBack) && (applied || changed.Count == 0) && Forget();
    });

    /// The file is damaged, so the old values are gone. Sleeping when the lid closes is what Windows does by itself.
    private bool RestoreWithoutBackup()
    {
        if (plans.ActivePlan() is not Guid plan) return false;
        foreach (var onBattery in new[] { false, true })
        {
            if (plans.Read(plan, SleepSetting.LidClose, onBattery) != Awake) continue;
            if (!plans.Write(plan, SleepSetting.LidClose, onBattery, LidSleeps)) return false;
        }
        return plans.Apply() && Forget();
    }

    private bool Forget()
    {
        try { File.Delete(file); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return !OwesRestore;
    }

    private List<SavedValue>? Saved() => SleepBackup.Read(SafeFile.Read(file));

    /// The app, its guard and the clean-up at sign-in must never do this at the same time.
    private T Alone<T>(Func<T> work)
    {
        using var mutex = new Mutex(false, mutexName);
        var mine = false;
        try
        {
            try { mine = mutex.WaitOne(TimeSpan.FromSeconds(10)); } catch (AbandonedMutexException) { mine = true; }
            return work();
        }
        finally { if (mine) mutex.ReleaseMutex(); }
    }
}
