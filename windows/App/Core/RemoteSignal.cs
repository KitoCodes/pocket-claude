using System;

namespace PocketClaude;

/// What Claude's Remote Control output tells us about its state.
enum RemoteSignal { None, Connected, ServedByClaudeApp, NeedsConsent, NeedsTrust, NeedsLogin }

static class RemoteSignals
{
    public static RemoteSignal Detect(string output)
    {
        bool Says(string text) => output.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        if (Says("Enable Remote Control?")) return RemoteSignal.NeedsConsent;
        if (Says("workspace not trusted")) return RemoteSignal.NeedsTrust;
        if (Says("must be logged in") || Says("requires a claude.ai subscription") || Says("requires a full-scope login"))
            return RemoteSignal.NeedsLogin;
        if (Says("already served by the Claude app")) return RemoteSignal.ServedByClaudeApp;
        if (Says("https://claude.ai/code")) return RemoteSignal.Connected;
        return RemoteSignal.None;
    }
}
