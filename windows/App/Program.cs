using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace PocketClaude;

static class Program
{
    [STAThread]
    static int Main(string[] arguments)
    {
        var mode = arguments.FirstOrDefault();
        var rest = arguments.Skip(1).ToArray();
        switch (mode)
        {
            case null: return OpenApp();
            // A web page can open this link, so it gets nothing but this one word.
            case Modes.Link:
                if (rest.Length == 1 && OffLink.IsOff(rest[0])) SingleCopy.RingOff();
                return 0;
            case Modes.StartGuard when rest.Length == 2: return Guard.Launch(rest[0], rest[1]);
            case Modes.Watch when rest.Length == 2: return Guard.Watch(Number(rest[0]), long.Parse(rest[1], CultureInfo.InvariantCulture), PocketController.NewKeeper);
            case Modes.Restore: return RestoreAfterPowerCut();
            case Modes.Interrupt when rest.Length == 1: return PressControlC(Number(rest[0]));
            case Modes.Setup when rest.Length == 1: return SetupWindow.Run(rest[0]);
            case Modes.Pictures when rest.Length == 1: return Pictures.Draw(rest[0]);
            default: return 2;
        }
    }

    private static int Number(string text) => int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);

    private static int OpenApp()
    {
        using var copy = SingleCopy.Claim();
        if (copy != null) return new PocketApp(copy).Run();
        if (SingleCopy.OtherPlace() is string other)
        {
            MessageBox.Show($"You have two copies, and only one can be open. To use this one, quit the other one first. Then delete the other one. Your settings stay.\n\nThe other one is here:\n{other}",
                "Another Pocket Claude is already open", MessageBoxButton.OK, MessageBoxImage.Information);
            return 0;
        }
        const int anyone = -1;
        Native.AllowSetForegroundWindow(anyone);
        SingleCopy.RingShow();
        return 0;
    }

    /// Windows runs this once at sign-in, if the PC lost power while Pocket Claude was on.
    private static int RestoreAfterPowerCut()
    {
        if (SingleCopy.IsOpen) return 0; // the app does it itself
        if (!PocketController.NewKeeper().Restore()) return 1;
        Traces.PromiseRestore(false);
        return 0;
    }

    private static int PressControlC(int process)
    {
        Native.FreeConsole();
        if (!Native.AttachConsole(process)) return 1;
        Native.SetConsoleCtrlHandler(null, true); // not for me
        const uint controlC = 0, everyoneInThatConsole = 0;
        return Native.GenerateConsoleCtrlEvent(controlC, everyoneInThatConsole) ? 0 : 1;
    }
}
