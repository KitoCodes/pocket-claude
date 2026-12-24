using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PocketClaude;

/// Holds a process and everything it starts. When the box goes away, so do they, even if this app crashes.
sealed class ProcessBox : IDisposable
{
    private IntPtr job;

    /// null when Windows won't make one.
    public static ProcessBox? Around(Process process)
    {
        const uint endWithTheBox = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
        var box = new ProcessBox { job = Native.CreateJobObject(IntPtr.Zero, null) };
        if (box.job == IntPtr.Zero) return null;
        var limits = new Native.JobLimits { Flags = endWithTheBox };
        if (Native.SetInformationJobObject(box.job, 9, ref limits, Marshal.SizeOf(limits)) && Native.AssignProcessToJobObject(box.job, process.Handle)) return box;
        box.Dispose();
        return null;
    }

    public void Dispose()
    {
        if (job != IntPtr.Zero) Native.CloseHandle(job);
        job = IntPtr.Zero;
    }
}
