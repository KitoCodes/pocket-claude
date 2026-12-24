using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace PocketClaude;

/// A second, tiny copy of this app that waits. If the app ends without cleaning up, it puts your lid settings back.
static class Guard
{
    private static string NameFor(int pid) => $@"Local\PocketClaude.Guard.{pid}";
    private static string StopFor(int pid) => $@"Local\PocketClaude.Guard.{pid}.Stop";

    // MARK: In the app

    public static bool IsWatchingMe()
    {
        using var me = Process.GetCurrentProcess();
        if (!Mutex.TryOpenExisting(NameFor(me.Id), out var mutex)) return false;
        mutex.Dispose();
        return true;
    }

    /// Goes through a middle process that ends at once. So "End process tree" in Task Manager doesn't find the guard.
    public static bool Start()
    {
        if (IsWatchingMe()) return true;
        using var me = Process.GetCurrentProcess();
        var start = me.StartTime.ToFileTimeUtc().ToString(CultureInfo.InvariantCulture);
        try { using (Process.Start(new ProcessStartInfo(Places.Exe, $"{Modes.StartGuard} {me.Id} {start}") { UseShellExecute = false })) { } }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { return false; }
        for (var i = 0; i < 100; i++)
        {
            if (IsWatchingMe()) return true;
            Thread.Sleep(100);
        }
        return false;
    }

    public static void Stop()
    {
        using var me = Process.GetCurrentProcess();
        if (!EventWaitHandle.TryOpenExisting(StopFor(me.Id), out var stop)) return;
        stop.Set();
        stop.Dispose();
        for (var i = 0; i < 30 && IsWatchingMe(); i++) Thread.Sleep(100); // a leaving guard must not look like a working one
    }

    // MARK: In the second copy

    public static int Launch(string pid, string started)
    {
        using (Process.Start(new ProcessStartInfo(Places.Exe, $"{Modes.Watch} {pid} {started}") { UseShellExecute = false })) { }
        return 0;
    }

    public static int Watch(int pid, long started, Func<SleepKeeper> keeper)
    {
        Process app;
        try
        {
            app = Process.GetProcessById(pid);
            if (Math.Abs(app.StartTime.ToFileTimeUtc() - started) > TimeSpan.TicksPerSecond) return 1; // another program with the same number
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { return Finish(keeper()); }

        using (app)
        using (var stop = new EventWaitHandle(false, EventResetMode.ManualReset, StopFor(pid)))
        using (var here = new Mutex(false, NameFor(pid), out var alone))
        {
            if (!alone) return 0;
            LidWatch.Start();
            using var ended = new ManualResetEvent(false) { SafeWaitHandle = new Microsoft.Win32.SafeHandles.SafeWaitHandle(app.Handle, false) };
            if (WaitHandle.WaitAny(new WaitHandle[] { ended, stop }) == 1) return 0; // the app turned off normally
        }
        return Finish(keeper());
    }

    /// Nobody else is left to do this, so one failure must not leave the PC awake in a bag.
    private static int Finish(SleepKeeper keeper)
    {
        if (!keeper.OwesRestore) return 0;
        var own = keeper.OwnLidAction(Battery.Read().OnBattery);
        for (var i = 0; !keeper.Restore(); i++)
        {
            if (SingleCopy.IsOpen) return 0; // you opened the app again, and it does this itself
            Thread.Sleep(TimeSpan.FromSeconds(i < 10 ? 2 : 30));
        }
        Traces.PromiseRestore(false);
        // The lid closed long ago, so Windows won't act on it again by itself.
        const uint doNothing = 0;
        if (LidWatch.IsClosed == true && own != doNothing) Sleeper.SleepNow(own);
        return 0;
    }
}
