using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PocketClaude;

/// The places where Claude Code can be.
static class ClaudePaths
{
    private const string Exe = "claude.exe";
    private const string InNpm = @"node_modules\@anthropic-ai\claude-code\bin\claude.exe";

    /// Best first: Claude's own installer, npm, WinGet, then everything on the PATH.
    public static IEnumerable<string> Candidates(string home, string appData, string localAppData, IEnumerable<string> pathFolders)
    {
        yield return Path.Combine(home, @".local\bin", Exe);
        yield return Path.Combine(appData, "npm", InNpm);
        yield return Path.Combine(localAppData, @"Microsoft\WinGet\Links", Exe);
        foreach (var folder in pathFolders.Where(IsUsable))
        {
            yield return Path.Combine(folder, Exe);
            yield return Path.Combine(folder, InNpm);
        }
    }

    public static IEnumerable<string> Split(string? path) =>
        (path ?? "").Split(';').Select(part => Environment.ExpandEnvironmentVariables(part.Trim().Trim('"')));

    private static bool IsUsable(string folder)
    {
        if (folder.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || folder.Length < 3 || folder[1] != ':') return false;
        // The Claude desktop app is also called claude.exe, and can be in these.
        return !Has(folder, @"\Microsoft\WindowsApps") && !Has(folder, @"\AnthropicClaude");
    }

    private static bool Has(string text, string part) => text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
}
