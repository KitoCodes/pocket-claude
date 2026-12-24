using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace PocketClaude;

/// What the welcome needs to know about Claude Code on this PC.
enum ClaudeCode { Checking, Missing, SignedOut, Ready }

static class ClaudeCodes
{
    public static Task<ClaudeCode> Check(string? claude) => Task.Run(() =>
    {
        if (claude == null) return ClaudeCode.Missing;
        return IsSignedIn(claude) ? ClaudeCode.Ready : ClaudeCode.SignedOut;
    });

    public static bool IsSignedIn(string claude)
    {
        var start = new ProcessStartInfo(claude, "auth status")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        Places.Clean(start.EnvironmentVariables);
        try
        {
            using var process = Process.Start(start);
            process.StandardInput.Close();
            process.OutputDataReceived += (_, _) => { }; // the answer names your account, so nobody reads it
            process.ErrorDataReceived += (_, _) => { };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            if (process.WaitForExit(30_000)) return process.ExitCode == 0;
            process.Kill();
            return false;
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { return false; }
    }
}
