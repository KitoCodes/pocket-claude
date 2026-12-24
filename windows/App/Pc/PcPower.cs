using System;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;

namespace PocketClaude;

/// What this PC can do. It doesn't change while Windows runs.
sealed class PcAbilities
{
    public readonly bool HasLid, ModernStandby;

    private PcAbilities(bool hasLid, bool modernStandby) { HasLid = hasLid; ModernStandby = modernStandby; }

    public static readonly PcAbilities ThisPc = Read();

    private static PcAbilities Read()
    {
        // SYSTEM_POWER_CAPABILITIES in winnt.h: LidPresent is byte 2 and AoAc, "always on, always connected", is byte 20.
        var facts = new byte[76];
        var known = Native.CallNtPowerInformation(4, IntPtr.Zero, 0, facts, (uint)facts.Length) == 0;
        return new PcAbilities(known && facts[2] != 0, known && facts[20] != 0);
    }
}

static class Battery
{
    public static (int? Percent, bool OnBattery) Read()
    {
        if (!Native.GetSystemPowerStatus(out var status)) return (null, false);
        var none = status.Flag != 255 && (status.Flag & 128) != 0;
        return (none || status.Percent > 100 ? null : status.Percent, !none && status.Line == 0);
    }
}

/// Windows tells us when the lid or the screen changes. It says the current state right away, if there is a lid at all.
static class LidWatch
{
    private static readonly Guid Lid = new("BA3E0F4D-B817-4094-A2D1-D56379E6A0F3");
    private static readonly Guid Screen = new("6FE69556-704A-47A0-8F24-C28D936FDA47");
    private static Native.PowerNews? keepAlive;
    private static int closed = -1, wasClosed;

    /// null when Windows doesn't know of a lid.
    public static bool? IsClosed => closed < 0 ? null : closed == 1;
    /// False when nobody can see the screen, so nothing needs to move.
    public static bool ScreenIsOn { get; private set; } = true;
    /// Comes from another thread.
    public static event Action? Changed;

    /// Whether the lid was closed at any moment since the last time you asked.
    public static bool WasClosed() => Interlocked.Exchange(ref wasClosed, closed == 1 ? 1 : 0) == 1 || closed == 1;

    public static void Start()
    {
        if (keepAlive != null) return;
        keepAlive = Hear;
        var subscription = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.PowerSubscription))); // needed for as long as the app runs
        Marshal.StructureToPtr(new Native.PowerSubscription { Callback = keepAlive }, subscription, false);
        foreach (var setting in new[] { Lid, Screen })
        {
            var id = setting;
            Native.PowerSettingRegisterNotification(ref id, 2, subscription, out _);
        }
    }

    private static uint Hear(IntPtr context, uint kind, IntPtr news)
    {
        const uint settingChanged = 0x8013;
        if (kind != settingChanged || news == IntPtr.Zero) return 0;
        var setting = (Guid)Marshal.PtrToStructure(news, typeof(Guid));
        var value = Marshal.ReadInt32(news, 20);
        if (setting == Lid)
        {
            closed = value == 0 ? 1 : 0;
            if (closed == 1) Interlocked.Exchange(ref wasClosed, 1);
        }
        if (setting == Screen) ScreenIsOn = value != 0;
        Changed?.Invoke();
        return 0;
    }
}

/// Asks Windows whether it slows the PC down because of heat.
static class HeatSensor
{
    /// null when this PC has no heat sensor that Windows can read. Slow, so never call it from the window's own thread.
    public static bool? IsSlowedByHeat()
    {
        try
        {
            using var search = new ManagementObjectSearcher(@"root\cimv2",
                "SELECT PercentPassiveLimit, ThrottleReasons FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation");
            search.Options.Timeout = TimeSpan.FromSeconds(8);
            bool? hot = null;
            using var zones = search.Get();
            foreach (ManagementBaseObject zone in zones)
                using (zone) hot = (hot ?? false) || (Convert.ToUInt32(zone["PercentPassiveLimit"]) < 100 && Convert.ToUInt32(zone["ThrottleReasons"]) != 0);
            return hot;
        }
        catch (Exception error) when (error is ManagementException or COMException or UnauthorizedAccessException or InvalidCastException or FormatException) { return null; }
    }
}

/// While this is held, Windows doesn't fall asleep by itself. Windows drops it when the app ends, however it ends.
/// It doesn't help against closing the lid: that is what SleepKeeper is for.
sealed class AwakeRequest : IDisposable
{
    private const int System = 1, Execution = 3;
    private IntPtr request;

    public bool IsHeld { get; private set; }

    public bool Hold()
    {
        if (IsHeld) return true;
        const uint plainText = 1;
        var reason = new Native.Reason { Version = 0, Flags = plainText, Text = "Pocket Claude keeps this PC awake, so Claude can answer your phone." };
        var fresh = Native.PowerCreateRequest(ref reason);
        if (fresh == IntPtr.Zero || fresh == new IntPtr(-1)) return false;
        request = fresh;
        IsHeld = Native.PowerSetRequest(request, System);
        if (IsHeld) Native.PowerSetRequest(request, Execution); // helps some PCs, and isn't there on others
        else Release();
        return IsHeld;
    }

    /// Windows ends requests when the PC sleeps. The new one starts before the old one goes, so there is never a gap.
    public bool HoldAgain()
    {
        var old = request;
        request = IntPtr.Zero;
        IsHeld = false;
        var held = Hold();
        Drop(old);
        return held;
    }

    public void Release()
    {
        Drop(request);
        request = IntPtr.Zero;
        IsHeld = false;
    }

    public void Dispose() => Release();

    /// Windows clears a request when its handle closes.
    private static void Drop(IntPtr old) { if (old != IntPtr.Zero) Native.CloseHandle(old); }
}

static class Sleeper
{
    /// Hibernates only when that is what the person's own lid setting does.
    public static void SleepNow(uint? ownLidAction)
    {
        const uint hibernate = 2;
        AllowMyself();
        if (Native.SetSuspendState(ownLidAction == hibernate, false, false)) return;
        // A Modern Standby PC goes to sleep when its screen turns off.
        Native.SendMessageTimeout(new IntPtr(0xFFFF), 0x0112, new IntPtr(0xF170), new IntPtr(2), 2, 1000, out _);
    }

    /// Everybody has the right to put their PC to sleep, but a program has to switch it on first.
    private static void AllowMyself()
    {
        if (!Native.OpenProcessToken(Native.GetCurrentProcess(), 0x28, out var token)) return;
        try
        {
            if (!Native.LookupPrivilegeValue(null, "SeShutdownPrivilege", out var id)) return;
            var wanted = new Native.Privilege { Count = 1, Id = id, Attributes = 2 };
            Native.AdjustTokenPrivileges(token, false, ref wanted, 0, IntPtr.Zero, IntPtr.Zero);
        }
        finally { Native.CloseHandle(token); }
    }
}
