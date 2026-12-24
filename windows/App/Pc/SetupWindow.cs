using System;
using System.Diagnostics;
using System.Text;

namespace PocketClaude;

/// A console window with Claude's own questions. Those answers have to come from the person.
static class SetupWindow
{
    public const string SignIn = "sign-in", Connect = "connect";

    /// Opens the window from the app. The folder becomes its working folder, so no name can be misread as a command.
    public static bool Open(string what, string folder)
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(Places.Exe, $"{Modes.Setup} {what}") { WorkingDirectory = folder, UseShellExecute = true })) return true;
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or System.IO.FileNotFoundException) { return false; }
    }

    /// Runs inside that window.
    public static int Run(string what)
    {
        if (!Native.AllocConsole()) return 1;
        Console.OutputEncoding = new UTF8Encoding(false);
        Console.Title = "Pocket Claude";
        Console.CancelKeyPress += (_, press) => press.Cancel = true; // Ctrl+C is for Claude, not for this window
        if (Places.Claude is not string claude)
        {
            Console.WriteLine("I can't find Claude Code on this PC. Install it, then try again.");
            return Goodbye(1);
        }
        if (what == SignIn)
        {
            var done = Claude(claude, "auth login") == 0;
            Console.WriteLine(done ? "You are signed in. Close this window and go back to Pocket Claude." : "That didn't work. Close this window and try again.");
            return Goodbye(done ? 0 : 1);
        }
        Console.WriteLine("Looking for your Claude account. This takes a few seconds.");
        if (!ClaudeCodes.IsSignedIn(claude)) Claude(claude, "auth login");
        Console.WriteLine();
        Console.WriteLine($"Folder: {Environment.CurrentDirectory}");
        Console.WriteLine("Read the questions below. If you agree, type y and press Enter.");
        Console.WriteLine("When Claude says it is ready, press Ctrl+C and close this window.");
        Console.WriteLine();
        Claude(claude, "remote-control");
        Console.WriteLine();
        Console.WriteLine("You can close this window now and go back to Pocket Claude.");
        return Goodbye(0);
    }

    private static int Claude(string claude, string arguments)
    {
        var start = new ProcessStartInfo(claude, arguments) { UseShellExecute = false };
        Places.Clean(start.EnvironmentVariables);
        try
        {
            using var process = Process.Start(start);
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            Console.WriteLine($"Claude Code didn't start: {error.Message}");
            return 1;
        }
    }

    private static int Goodbye(int code)
    {
        try { Console.ReadKey(true); } catch (InvalidOperationException) { }
        return code;
    }
}
