using System;
using System.Runtime.InteropServices;

namespace PocketClaude;

/// The real power plans of this PC, through Microsoft's own functions. No admin rights needed on Windows 10 and 11.
sealed class PowerPlans : IPowerPlans
{
    private const uint Success = 0;
    private const int WriteAccess = 0x20006; // KEY_WRITE

    private static (Guid Group, Guid Setting) Ids(SleepSetting setting) => setting switch
    {
        SleepSetting.LidClose => (new Guid("4f971e89-eebd-4455-a8de-9e59040e7347"), new Guid("5ca83367-6e45-459f-a27b-476b1d01c936")),
        _ => (new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20"), new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da")),
    };

    public Guid? ActivePlan()
    {
        if (Native.PowerGetActiveScheme(IntPtr.Zero, out var memory) != Success) return null;
        try { return (Guid)Marshal.PtrToStructure(memory, typeof(Guid)); } finally { Native.LocalFree(memory); }
    }

    public bool Exists(Guid plan)
    {
        const int plans = 16; // ACCESS_SCHEME
        var found = Guid.Empty;
        for (uint index = 0; ; index++)
        {
            uint size = 16;
            if (Native.PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, plans, index, ref found, ref size) != Success)
                return index == 0; // the list itself can't be read, so don't conclude that the plan is gone
            if (found == plan) return true;
        }
    }

    public uint? Read(Guid plan, SleepSetting setting, bool onBattery)
    {
        var (group, id) = Ids(setting);
        var answer = onBattery
            ? Native.PowerReadDCValueIndex(IntPtr.Zero, ref plan, ref group, ref id, out var value)
            : Native.PowerReadACValueIndex(IntPtr.Zero, ref plan, ref group, ref id, out value);
        return answer == Success ? value : null;
    }

    public bool Write(Guid plan, SleepSetting setting, bool onBattery, uint value)
    {
        var (group, id) = Ids(setting);
        return Success == (onBattery
            ? Native.PowerWriteDCValueIndex(IntPtr.Zero, ref plan, ref group, ref id, value)
            : Native.PowerWriteACValueIndex(IntPtr.Zero, ref plan, ref group, ref id, value));
    }

    /// New values only count once the plan in use is chosen again.
    public bool Apply() => ActivePlan() is Guid plan && Native.PowerSetActiveScheme(IntPtr.Zero, ref plan) == Success;

    public Access MayChange(SleepSetting setting, bool onBattery)
    {
        var id = Ids(setting).Setting;
        const uint disabledByPolicy = 1260;
        return Native.PowerSettingAccessCheckEx(onBattery ? 1 : 0, ref id, WriteAccess) switch { Success => Access.Yes, disabledByPolicy => Access.RuleForbids, _ => Access.No };
    }
}
