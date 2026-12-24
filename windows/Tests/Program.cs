using System;
using System.Linq;

namespace PocketClaude;

/// Tests.exe                                         the rules, without touching the PC
/// Tests.exe pc     POCKET-CLAUDE.EXE CLAUDE.EXE FOLDER   the real app on this PC, with a pretend Claude
/// Tests.exe real   POCKET-CLAUDE.EXE FOLDER              the real app with the real Claude Code, signed out
/// Tests.exe lid                                     may this account change the lid setting, and does it come back?
/// Tests.exe agents                                  when did an agent last work?
static class Program
{
    private static int failures, checks;

    public static void Check(bool good, string what)
    {
        checks++;
        if (!good) failures++;
        if (!good || PcTests.IsRunning) Console.WriteLine($"{(good ? "ok    " : "FAILED")} {what}");
    }

    public static void Same<T>(T got, T wanted, string what) => Check(Equals(got, wanted), Equals(got, wanted) ? what : $"{what}: got [{got}], wanted [{wanted}]");

    [STAThread]
    private static int Main(string[] arguments)
    {
        switch (arguments.FirstOrDefault())
        {
            case null: RuleTests.All(); break;
            case "pc": PcTests.All(arguments[1], arguments[2], arguments[3]); break;
            case "real": PcTests.RealClaude(arguments[1], arguments[2]); break;
            case "lid": LidTest.Run(); break;
            case "agents":
                var now = DateTime.UtcNow;
                var last = WorkWatch.LastWork(Places.Sessions, now, Places.Processes);
                Console.WriteLine(last == null ? "no agents" : last == now ? "working now" : $"last worked {last:o}");
                return 0;
            default: Console.WriteLine("I don't know that test."); return 2;
        }
        Console.WriteLine($"{checks - failures} of {checks} checks passed.");
        return failures == 0 ? 0 : 1;
    }
}
