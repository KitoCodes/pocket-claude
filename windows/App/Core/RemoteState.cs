using System;

namespace PocketClaude;

enum RemoteKind
{
    Stopped, Starting, Connected,
    /// The Claude desktop app already answers the phone for this folder. We keep checking, so we take over if it stops.
    ServedByClaudeApp,
    NeedsSetup, Retrying,
}

/// Where Remote Control is, with the words to show for it.
readonly struct RemoteState : IEquatable<RemoteState>
{
    public readonly RemoteKind Kind;
    private readonly string? text;
    public string Text => text ?? "";

    private RemoteState(RemoteKind kind, string? text = null) { Kind = kind; this.text = text; }

    public static readonly RemoteState Stopped = new(RemoteKind.Stopped);
    public static readonly RemoteState Starting = new(RemoteKind.Starting);
    public static readonly RemoteState Connected = new(RemoteKind.Connected);
    public static readonly RemoteState ServedByClaudeApp = new(RemoteKind.ServedByClaudeApp);
    public static RemoteState NeedsSetup(string text) => new(RemoteKind.NeedsSetup, text);
    public static RemoteState Retrying(string text) => new(RemoteKind.Retrying, text);

    public bool Equals(RemoteState other) => Kind == other.Kind && Text == other.Text;
    public override bool Equals(object? other) => other is RemoteState state && Equals(state);
    public override int GetHashCode() => Text.GetHashCode() ^ (int)Kind;
    public override string ToString() => Text.Length == 0 ? Kind.ToString() : $"{Kind}: {Text}";
}
