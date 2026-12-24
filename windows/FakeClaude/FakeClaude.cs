using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

/// A pretend Claude Code for the tests. It does what the word in `behaviour.txt`, next to it, says,
/// and writes down what happened in `log.txt`.
static class FakeClaude
{
    private static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory;
    private static string Behaviour => File.ReadAllText(Path.Combine(Folder, "behaviour.txt")).Trim();

    private static void Log(string text) => File.AppendAllText(Path.Combine(Folder, "log.txt"), text + Environment.NewLine);

    private static int Main(string[] arguments)
    {
        var command = string.Join(" ", arguments);
        if (command == "child")
        {
            // Something Claude started that ignores Ctrl+C. Only the box ends it.
            Console.CancelKeyPress += (_, press) => press.Cancel = true;
            Thread.Sleep(Timeout.Infinite);
        }
        if (command == "auth status") return Behaviour == "login" ? 1 : 0;

        var secrets = Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .Count(name => name.StartsWith("claude", StringComparison.OrdinalIgnoreCase) || name.StartsWith("anthropic", StringComparison.OrdinalIgnoreCase));
        Log($"run [{command}] in [{Environment.CurrentDirectory}] with {secrets} secrets");
        if (!command.StartsWith("remote-control")) return 0;

        switch (Behaviour)
        {
            case "trust": Console.Error.WriteLine("Error: Workspace not trusted. Run claude in this folder first."); return 1;
            case "login": Console.Error.WriteLine("Error: You must be logged in to use Remote Control."); return 1;
            case "consent": Console.Write("Enable Remote Control? (y/n) "); return 1;
            case "app": Console.WriteLine("This folder is already served by the Claude app."); return 0;
            case "crash": Console.WriteLine("https://claude.ai/code/pretend"); Thread.Sleep(2000); return 1;
            case "broken": Console.WriteLine("first line\n\u001B[31mThe sky fell down\u001B[0m\n"); return 1;
        }
        using var stopped = new ManualResetEvent(false);
        Console.CancelKeyPress += (_, press) => { press.Cancel = true; stopped.Set(); };
        using var child = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "child") { UseShellExecute = false });
        Console.WriteLine("Continue on your phone: https://claude.ai/code/pretend");
        stopped.WaitOne();
        Log("said goodbye");
        return 0;
    }
}
