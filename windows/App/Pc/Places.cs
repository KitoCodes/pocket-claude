using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace PocketClaude;

/// Where things are on this PC.
static class Places
{
    public static readonly string Exe = Assembly.GetEntryAssembly()?.Location ?? "";
    public static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static readonly string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    private static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public static readonly string Support = Path.Combine(AppData, "Pocket Claude");
    public static readonly string SettingsFile = Path.Combine(Support, "settings.json");
    public static readonly string BackupFile = Path.Combine(Support, "your-sleep-settings.json");
    /// The path of the copy that is open now, so a second copy can say where it is.
    public static readonly string OpenCopyFile = Path.Combine(Support, "open-copy.txt");
    public static readonly string Sessions = Path.Combine(Home, @".claude\sessions");

    /// The PATH can be newer in the registry than in this app, when Claude Code was installed a minute ago.
    private static IEnumerable<string> PathFolders() =>
        new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine }
            .SelectMany(place => ClaudePaths.Split(Environment.GetEnvironmentVariable("PATH", place))).Distinct(StringComparer.OrdinalIgnoreCase);

    public static string? Claude => ClaudePaths.Candidates(Home, AppData, LocalAppData, PathFolders()).FirstOrDefault(File.Exists);

    /// Claude must use the claude.ai login. Remote Control refuses to start when an API key in one of these overrides it.
    public static void Clean(StringDictionary environment)
    {
        foreach (var name in environment.Keys.Cast<string>().Where(IsClaudes).ToList()) environment.Remove(name);
        environment["PATH"] = string.Join(";", PathFolders().Where(folder => folder.Length > 0));
    }

    public static bool IsClaudes(string name) =>
        name.StartsWith("CLAUDE", StringComparison.OrdinalIgnoreCase) || name.StartsWith("ANTHROPIC", StringComparison.OrdinalIgnoreCase);

    public static WorkWatch.Lookup Processes { get; } = pid =>
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            try { return (ProcessThere.Running, process.StartTime.ToUniversalTime()); }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { return (ProcessThere.Running, null); }
        }
        catch (ArgumentException) { return (ProcessThere.Gone, null); }
    };
}
