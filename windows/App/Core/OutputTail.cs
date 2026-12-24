using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PocketClaude;

/// Keeps the last part of a process's output. Safe to use from any thread.
sealed class OutputTail
{
    private const int Limit = 8_000;
    private readonly object gate = new();
    private byte[] bytes = new byte[0]; // not text yet, because a letter can arrive in two pieces
    private RemoteSignal latest;

    public void Append(byte[] data, int count)
    {
        lock (gate)
        {
            var all = bytes.Concat(data.Take(count)).ToArray();
            bytes = all.Skip(Math.Max(0, all.Length - Limit)).ToArray();
            var signal = RemoteSignals.Detect(Text);
            if (signal != RemoteSignal.None) latest = signal;
        }
    }

    public RemoteSignal Signal { get { lock (gate) return latest; } }

    public string? LastLine
    {
        get
        {
            lock (gate)
                return Regex.Replace(Text, "\u001B\\[[0-9;?]*[A-Za-z]", "").Split('\r', '\n')
                    .Select(line => line.Trim()).LastOrDefault(line => line.Length > 0);
        }
    }

    private string Text => Encoding.UTF8.GetString(bytes);
}
