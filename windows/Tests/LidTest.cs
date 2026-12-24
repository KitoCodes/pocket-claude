using System;
using System.IO;
using static PocketClaude.Program;

namespace PocketClaude;

/// With the account that runs this: change the lid setting of this PC, read it back and put it back.
/// Where Windows says no, nothing may be left changed.
static class LidTest
{
    public static void Run()
    {
        var plans = new PowerPlans();
        var plan = plans.ActivePlan() ?? throw new InvalidOperationException("no active power plan");
        string Lid() => $"{plans.Read(plan, SleepSetting.LidClose, false)} {plans.Read(plan, SleepSetting.LidClose, true)} {plans.Read(plan, SleepSetting.SleepAfter, true)}";
        if (plans.Read(plan, SleepSetting.SleepAfter, true) == 0) plans.Write(plan, SleepSetting.SleepAfter, true, 900); // zero to zero would prove nothing
        var before = Lid();
        var file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lid-test", "saved.json");
        var keeper = new SleepKeeper(plans, file, holdsSleepTimer: true);
        var result = keeper.Hold();
        Console.WriteLine($"{Environment.UserName}: before [{before}], hold {result}, now [{Lid()}]");
        Same(keeper.IsHeld(), result == HoldResult.Held, "held only when Windows says so");
        if (result == HoldResult.Held) { Same(Lid(), "0 0 0", "all three values"); Check(keeper.Restore(), "restore"); }
        else if (File.Exists(file)) File.Delete(file);
        Same(Lid(), before, "the values from before");
    }
}
