using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PocketClaude;

/// What Windows says about a process number.
enum ProcessThere { Gone, Running }

/// Works out when Claude last did something on this PC, from the small status file Claude Code keeps for every
/// running agent. It reads only the process number, the status and two times, never the chats.
static class WorkWatch
{
    /// How long nobody may work before Pocket Claude turns itself off.
    public static readonly TimeSpan Limit = TimeSpan.FromHours(1);

    public static string? ReasonToStop(DateTime lastWork, DateTime now) => now - lastWork >= Limit ? "No Claude agent worked for an hour." : null;

    /// Looks a process up: is it there, and when did it start? The time is null when Windows won't say.
    public delegate (ProcessThere There, DateTime? Start) Lookup(int pid);

    /// null when no agent is running. When it can't tell, it says "now", so real work is never cut off by a guess. All times are UTC.
    public static DateTime? LastWork(string folder, DateTime now, Lookup lookup)
    {
        string[] files;
        try { files = Directory.GetFiles(folder, "*.json"); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return now; }
        return files.Select(file => LastWorkOf(file, now, lookup)).Max();
    }

    private static DateTime? LastWorkOf(string file, DateTime now, Lookup lookup)
    {
        // The file is named after the process. Other files here can hold secrets, so they are never opened.
        if (!int.TryParse(Path.GetFileNameWithoutExtension(file), NumberStyles.None, CultureInfo.InvariantCulture, out var pid)) return null;
        var (there, start) = lookup(pid);
        if (there == ProcessThere.Gone) return null; // an agent that crashed leaves its file behind
        if (Parse(file) is not Dictionary<string, object> session) return now;

        // Claude Code inside WSL counts processes on its own, so its number says nothing here.
        if (session.TryGetValue("pidDomain", out var domain) && domain is string name && !name.StartsWith("win32:", StringComparison.Ordinal)) return null;
        // Process numbers get reused, so a leftover file must not speak for another program.
        if (start is DateTime real && Started(session) is DateTime recorded && Math.Abs((recorded - real).TotalSeconds) >= 2) return null;

        // An open question or a command left running can stay for days, so those count only from when they began.
        session.TryGetValue("status", out var status);
        if ((status as string) is not ("idle" or "waiting" or "shell")) return now;
        if (!session.TryGetValue("statusUpdatedAt", out var updated) || Number(updated) is not double milliseconds) return now;
        if (milliseconds is < 1e12 or >= 1e13) return now;
        var time = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(milliseconds);
        return time < now ? time : now;
    }

    private static Dictionary<string, object>? Parse(string file)
    {
        try { return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(SafeFile.Read(file) ?? ""); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { return null; }
    }

    /// Claude Code writes the start as a Windows file time, in digits.
    private static DateTime? Started(Dictionary<string, object> session)
    {
        if (!session.TryGetValue("procStart", out var value) || value is not string digits) return null;
        if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)) return null;
        try { return DateTime.FromFileTimeUtc(ticks); } catch (ArgumentOutOfRangeException) { return null; }
    }

    private static double? Number(object value) =>
        value is int or long or decimal or double ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : null;
}
