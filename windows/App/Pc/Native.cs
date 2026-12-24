using System;
using System.Runtime.InteropServices;

namespace PocketClaude;

/// The Windows functions that .NET has no words for.
static class Native
{
    // Power plans. learn.microsoft.com/windows/win32/api/powersetting
    [DllImport("powrprof.dll")] public static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr plan);
    [DllImport("powrprof.dll")] public static extern uint PowerSetActiveScheme(IntPtr root, ref Guid plan);
    [DllImport("powrprof.dll")] public static extern uint PowerReadACValueIndex(IntPtr root, ref Guid plan, ref Guid group, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] public static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid plan, ref Guid group, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] public static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid plan, ref Guid group, ref Guid setting, uint value);
    [DllImport("powrprof.dll")] public static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid plan, ref Guid group, ref Guid setting, uint value);
    [DllImport("powrprof.dll")] public static extern uint PowerEnumerate(IntPtr root, IntPtr plan, IntPtr group, int what, uint index, ref Guid found, ref uint size);
    [DllImport("powrprof.dll")] public static extern uint PowerSettingAccessCheckEx(int what, ref Guid setting, int access);
    [DllImport("powrprof.dll")] public static extern uint CallNtPowerInformation(int what, IntPtr input, uint inputSize, [Out] byte[] output, uint outputSize);
    [DllImport("powrprof.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)]
    public static extern bool SetSuspendState([MarshalAs(UnmanagedType.U1)] bool hibernate, [MarshalAs(UnmanagedType.U1)] bool force, [MarshalAs(UnmanagedType.U1)] bool noWakeEvents);
    [DllImport("kernel32.dll")] public static extern IntPtr LocalFree(IntPtr memory);

    // Lid and screen news
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate uint PowerNews(IntPtr context, uint kind, IntPtr setting);
    [StructLayout(LayoutKind.Sequential)] public struct PowerSubscription { public PowerNews Callback; public IntPtr Context; }
    [DllImport("powrprof.dll")] public static extern uint PowerSettingRegisterNotification(ref Guid setting, uint flags, IntPtr recipient, out IntPtr registration);

    // Battery
    [StructLayout(LayoutKind.Sequential)] public struct PowerStatus { public byte Line, Flag, Percent, Saver; public int Seconds, FullSeconds; }
    [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool GetSystemPowerStatus(out PowerStatus status);
    [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();

    // Asking Windows to stay awake
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct Reason { public uint Version, Flags; [MarshalAs(UnmanagedType.LPWStr)] public string Text; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr PowerCreateRequest(ref Reason reason);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool PowerSetRequest(IntPtr request, int kind);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool CloseHandle(IntPtr handle);

    // The right to put the PC to sleep
    [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct Privilege { public uint Count; public long Id; public uint Attributes; }
    [DllImport("advapi32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool LookupPrivilegeValue(string? system, string name, out long id);
    [DllImport("advapi32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool AdjustTokenPrivileges(IntPtr token, [MarshalAs(UnmanagedType.Bool)] bool disableAll, ref Privilege wanted, int size, IntPtr before, IntPtr beforeSize);
    [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();

    // A box around Claude and everything it starts
    [StructLayout(LayoutKind.Sequential)] public struct JobLimits
    {
        public long ProcessTime, JobTime; public uint Flags; public UIntPtr MinimumSet, MaximumSet; public uint Processes; public UIntPtr Affinity; public uint Priority, Scheduling;
        public ulong ReadCount, WriteCount, OtherCount, ReadBytes, WriteBytes, OtherBytes; public UIntPtr ProcessMemory, JobMemory, PeakProcess, PeakJob;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr CreateJobObject(IntPtr security, string? name);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool SetInformationJobObject(IntPtr job, int kind, ref JobLimits limits, int size);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    // Consoles
    public delegate bool ConsoleSignal(uint kind);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool AllocConsole();
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool AttachConsole(int process);
    [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool FreeConsole();
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool GenerateConsoleCtrlEvent(uint kind, uint group);
    [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool SetConsoleCtrlHandler(ConsoleSignal? handler, [MarshalAs(UnmanagedType.Bool)] bool add);

    // Windows on the screen
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool AllowSetForegroundWindow(int process);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wide, IntPtr narrow, uint flags, uint wait, out IntPtr answer);
}
