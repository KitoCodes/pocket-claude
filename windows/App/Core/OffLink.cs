using System;

namespace PocketClaude;

/// `pocketclaude://off` is how Claude turns this off when asked from the phone.
/// There is deliberately no "on": a web page must not be able to keep the PC awake.
static class OffLink
{
    public const string Scheme = "pocketclaude";
    public const string Link = Scheme + "://off";

    /// Windows may add a slash at the end. Nothing else is allowed.
    public static bool IsOff(string? link) =>
        string.Equals(link, Link, StringComparison.OrdinalIgnoreCase) || string.Equals(link, Link + "/", StringComparison.OrdinalIgnoreCase);
}
