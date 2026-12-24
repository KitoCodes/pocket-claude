using System;
using System.IO;
using System.Threading;

namespace PocketClaude;

/// Only one copy can be open, because two would fight over the same lid settings.
/// A second start, or the link from your phone, only rings a bell in the first one.
sealed class SingleCopy : IDisposable
{
    private const string App = @"Local\PocketClaude.App", ShowBell = @"Local\PocketClaude.Show", OffBell = @"Local\PocketClaude.Off";
    private readonly Mutex here;
    private readonly EventWaitHandle show = new(false, EventResetMode.AutoReset, ShowBell);
    private readonly EventWaitHandle off = new(false, EventResetMode.AutoReset, OffBell);

    private SingleCopy(Mutex here) => this.here = here;

    public static bool IsOpen
    {
        get
        {
            if (!Mutex.TryOpenExisting(App, out var mutex)) return false;
            mutex.Dispose();
            return true;
        }
    }

    /// null when another copy is open.
    public static SingleCopy? Claim()
    {
        var mutex = new Mutex(false, App, out var first);
        if (!first) { mutex.Dispose(); return null; }
        try { SafeFile.Write(Places.OpenCopyFile, Places.Exe); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return new SingleCopy(mutex);
    }

    /// Where the open copy is, when it isn't this very file.
    public static string? OtherPlace()
    {
        var other = SafeFile.Read(Places.OpenCopyFile);
        return other == null || string.Equals(other, Places.Exe, StringComparison.OrdinalIgnoreCase) ? null : other;
    }

    /// The answers come from another thread.
    public void Listen(Action onShow, Action onOff)
    {
        ThreadPool.RegisterWaitForSingleObject(show, (_, _) => onShow(), null, Timeout.Infinite, false);
        ThreadPool.RegisterWaitForSingleObject(off, (_, _) => onOff(), null, Timeout.Infinite, false);
    }

    public static void RingShow() => Ring(ShowBell);
    public static void RingOff() => Ring(OffBell);

    private static void Ring(string name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var bell)) return;
        bell.Set();
        bell.Dispose();
    }

    public void Dispose() { show.Dispose(); off.Dispose(); here.Dispose(); }
}
