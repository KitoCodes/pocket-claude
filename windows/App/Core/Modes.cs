namespace PocketClaude;

/// Pocket-Claude.exe can also start as a helper. These words say which one.
static class Modes
{
    public const string Link = "--link", StartGuard = "--start-guard", Watch = "--watch", Restore = "--restore",
        Interrupt = "--interrupt", Setup = "--setup", Pictures = "--pictures";
}
