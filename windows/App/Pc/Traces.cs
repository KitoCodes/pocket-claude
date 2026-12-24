using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace PocketClaude;

/// Everything Pocket Claude writes in the registry. All of it is only for you, not for the whole PC.
static class Traces
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunOnce = @"Software\Microsoft\Windows\CurrentVersion\RunOnce";
    private const string LinkKey = @"Software\Classes\" + OffLink.Scheme;
    private const string Name = "Pocket Claude";

    // MARK: Open when I log in

    public static bool OpensAtLogin => Value(Run, Name) != null;

    /// Returns what to tell the person when it didn't work.
    public static string? SetOpensAtLogin(bool on)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(Run);
            if (on) key.SetValue(Name, $"\"{Places.Exe}\""); else key.DeleteValue(Name, false);
        }
        catch (Exception error) when (IsRefusal(error)) { return "Windows didn't allow it."; }
        return OpensAtLogin == on ? null : "Windows didn't allow it.";
    }

    // MARK: Putting the lid settings back after a power cut

    /// If the PC loses power while Pocket Claude is on, Windows runs this once when you sign in again.
    public static void PromiseRestore(bool on)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunOnce);
            if (on) key.SetValue(Name, $"\"{Places.Exe}\" {Modes.Restore}"); else key.DeleteValue(Name, false);
        }
        catch (Exception error) when (IsRefusal(error)) { } // the next start of the app does the same job
    }

    // MARK: The link that turns it off

    /// The app may have moved since last time, so this happens at every start.
    public static void RegisterLink()
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(LinkKey);
            key.SetValue(null, "URL:Pocket Claude");
            key.SetValue("URL Protocol", "");
            using var command = key.CreateSubKey(@"shell\open\command");
            command.SetValue(null, $"\"{Places.Exe}\" {Modes.Link} \"%1\"");
            if (OpensAtLogin) SetOpensAtLogin(true);
        }
        catch (Exception error) when (IsRefusal(error)) { } // then only turning off from the phone doesn't work
    }

    public static void RemoveAll()
    {
        SetOpensAtLogin(false);
        PromiseRestore(false);
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(LinkKey, false);
            Directory.Delete(Places.Support, true);
        }
        catch (Exception error) when (IsRefusal(error)) { }
    }

    private static string? Value(string path, string name)
    {
        try { using var key = Registry.CurrentUser.OpenSubKey(path); return key?.GetValue(name) as string; }
        catch (Exception error) when (IsRefusal(error)) { return null; }
    }

    private static bool IsRefusal(Exception error) => error is UnauthorizedAccessException or SecurityException or IOException;
}
