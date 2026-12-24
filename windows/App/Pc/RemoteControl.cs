using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace PocketClaude;

/// Runs `claude remote-control` and restarts it whenever it stops, until told to stop.
/// Claude itself gives up after about 10 minutes offline, so restarting is what brings
/// the phone connection back after a gap in signal.
sealed class RemoteControl
{
    private readonly Action<RemoteState> onChange;
    private readonly Func<string?> findClaude;
    private readonly string helper;
    private RemoteState state = RemoteState.Stopped;
    private CancellationTokenSource? running;
    private Task? supervisor;

    /// `helper` is Pocket-Claude.exe. It presses Ctrl+C for us.
    public RemoteControl(Func<string?> findClaude, string helper, Action<RemoteState> onChange)
    {
        this.findClaude = findClaude;
        this.helper = helper;
        this.onChange = onChange;
    }

    public RemoteState State
    {
        get => state;
        private set { if (!state.Equals(value)) { state = value; onChange(value); } }
    }

    public void Start(string folder)
    {
        if (supervisor != null) return;
        State = RemoteState.Starting;
        running = new CancellationTokenSource();
        supervisor = Supervise(folder, running.Token);
    }

    public async Task Stop()
    {
        if (supervisor == null) return;
        running!.Cancel();
        await supervisor;
        running.Dispose();
        running = null;
        supervisor = null;
        State = RemoteState.Stopped;
    }

    private async Task Supervise(string folder, CancellationToken stop)
    {
        var failures = 0;
        while (!stop.IsCancellationRequested)
        {
            var connected = await RunOnce(folder, stop);
            if (stop.IsCancellationRequested) return;
            failures = connected ? 1 : failures + 1;
            // When Claude needs an answer, notice quickly once it's given.
            var seconds = State.Kind == RemoteKind.NeedsSetup ? 5 : Retry.DelaySeconds(failures);
            try { await Task.Delay(TimeSpan.FromSeconds(seconds), stop); } catch (OperationCanceledException) { return; }
        }
    }

    /// Returns once Claude exits. The result says whether the phone had a connection.
    private async Task<bool> RunOnce(string folder, CancellationToken stop)
    {
        if (findClaude() is not string claude)
        {
            State = RemoteState.Retrying("Claude Code isn't installed, or is updating.");
            return false;
        }
        var start = new ProcessStartInfo(claude, "remote-control --name \"Pocket Claude\"")
        {
            WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        Places.Clean(start.EnvironmentVariables);
        using var process = new Process { StartInfo = start };
        var output = new OutputTail();
        try { process.Start(); }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            State = RemoteState.Retrying($"Couldn't start Claude: {error.Message.TrimEnd('.')}.");
            return false;
        }
        using var box = ProcessBox.Around(process);
        if (box == null)
        {
            // Without the box, a crash of this app would leave Claude running with nobody in charge.
            TryKill(process);
            State = RemoteState.Retrying("Windows didn't let me look after Claude.");
            return false;
        }
        process.StandardInput.Close();
        var reading = Task.WhenAll(Pump(process.StandardOutput.BaseStream, output), Pump(process.StandardError.BaseStream, output));

        while (!process.HasExited)
        {
            if (stop.IsCancellationRequested)
            {
                await EndGently(process);
                return false; // leaving the box ends whatever is left
            }
            if (output.Signal == RemoteSignal.Connected) State = RemoteState.Connected;
            if (output.Signal == RemoteSignal.ServedByClaudeApp) State = RemoteState.ServedByClaudeApp;
            await Task.Delay(300);
        }
        await Task.WhenAny(reading, Task.Delay(1000)); // the last words. Something Claude started may keep the line open.
        if (stop.IsCancellationRequested) return false;
        State = output.Signal switch
        {
            RemoteSignal.NeedsConsent => RemoteState.NeedsSetup("Press the button, then type y and press Enter."),
            RemoteSignal.NeedsTrust => RemoteState.NeedsSetup("Press the button, then type y to trust this folder."),
            RemoteSignal.NeedsLogin => RemoteState.NeedsSetup("Press the button, then sign in to Claude."),
            RemoteSignal.Connected => RemoteState.Retrying("Connection dropped."),
            RemoteSignal.ServedByClaudeApp => RemoteState.ServedByClaudeApp,
            _ => RemoteState.Retrying(output.LastLine ?? "Claude stopped without a message."),
        };
        return output.Signal is RemoteSignal.Connected or RemoteSignal.ServedByClaudeApp;
    }

    /// Presses Ctrl+C, so Claude can tell your phone that it's leaving. It gets five seconds.
    private async Task EndGently(Process process)
    {
        try { using (Process.Start(new ProcessStartInfo(helper, $"{Modes.Interrupt} {process.Id}") { UseShellExecute = false, CreateNoWindow = true })) { } }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { }
        for (var i = 0; i < 50 && !process.HasExited; i++) await Task.Delay(100);
        if (!process.HasExited) TryKill(process);
    }

    private static void TryKill(Process process)
    {
        try { process.Kill(); } catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }

    private static Task Pump(Stream from, OutputTail to) => Task.Run(() =>
    {
        var buffer = new byte[4096];
        try { for (int count; (count = from.Read(buffer, 0, buffer.Length)) > 0;) to.Append(buffer, count); }
        catch (Exception error) when (error is IOException or ObjectDisposedException) { }
    });
}
