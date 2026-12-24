namespace PocketClaude;

enum Mood { Asleep, Waking, Ready, NeedsHelp }
enum Fix { None, FinishSetup, RestoreSleep }

/// Everything the panel shows, worked out from plain values so it can be tested.
sealed class PanelState
{
    public bool IsOn, IsBusy;
    public RemoteState Remote = RemoteState.Stopped;
    /// When on: the PC really is told to stay awake. When off: that is still left over and must go.
    public bool KeptAwake;
    public Trust Trust;
    public int? BatteryPercent;
    public bool OnBattery;
    public int MinimumBattery = Safety.DefaultMinimumBattery;
    public bool TurnsOffWhenIdle = true;
    public bool CanTellHeat = true;
    public bool HasLid = true;
    public string FolderName = "";
    public bool HasFolder = true;
    public string? Notice;

    private bool Connected => Remote.Kind is RemoteKind.Connected or RemoteKind.ServedByClaudeApp;

    public Mood Mood
    {
        get
        {
            if (IsBusy) return Mood.Waking;
            if (!IsOn) return KeptAwake ? Mood.NeedsHelp : Mood.Asleep;
            if (!KeptAwake) return Mood.NeedsHelp;
            if (Connected) return HasLid && Trust != Trust.Good ? Mood.NeedsHelp : Mood.Ready;
            return Remote.Kind == RemoteKind.NeedsSetup ? Mood.NeedsHelp : Mood.Waking;
        }
    }

    public string Headline
    {
        get
        {
            if (IsBusy) return "One moment…";
            if (!IsOn) return KeptAwake ? "I can't fall asleep" : "Fast asleep";
            if (!KeptAwake) return "I might doze off";
            if (Connected)
            {
                if (!HasLid) return "Ready for your phone";
                return Trust switch { Trust.Good => "Ready for your bag", Trust.Untested => "Try me on a table first", _ => "I might doze off" };
            }
            return Remote.Kind switch
            {
                RemoteKind.NeedsSetup => "I need your help",
                RemoteKind.Retrying => "Trying again…",
                _ => "Getting ready…",
            };
        }
    }

    public string Advice
    {
        get
        {
            if (IsBusy) return "This takes a few seconds.";
            if (!IsOn)
                return KeptAwake
                    ? "Your PC still won't sleep when the lid closes. It would stay awake in your bag."
                    : "Flip the switch to use Claude from your phone.";
            if (!KeptAwake) return "Something let your PC sleep again. Turn me off and on.";
            if (Connected) return ReadyAdvice;
            return Remote.Kind switch
            {
                RemoteKind.NeedsSetup => Remote.Text,
                RemoteKind.Retrying => $"{Remote.Text} I'll keep trying.",
                _ => "Keep the lid open until I say I'm ready.",
            };
        }
    }

    private string ReadyAdvice
    {
        get
        {
            if (HasLid && Trust == Trust.Untested)
                return "Your phone can connect. But this kind of PC may fall asleep on battery. Close the lid here for 20 minutes to find out, or plug in.";
            if (HasLid && Trust == Trust.FellAsleep)
                return OnBattery
                    ? "This PC fell asleep on battery with the lid closed. Keep it plugged in."
                    : "This PC fell asleep with the lid closed. Keep the lid open.";
            var app = Remote.Kind == RemoteKind.ServedByClaudeApp;
            if (!HasLid)
                return app ? "The Claude app on this PC is answering your phone. Keep it open." : "On your phone, open Claude, then Code. I can't find a lid on this PC.";
            return app
                ? "You can close the lid. The Claude app on this PC is answering your phone. Keep it open."
                : "You can close the lid. On your phone, open Claude, then Code.";
        }
    }

    public Fix Fix
    {
        get
        {
            if (IsBusy) return Fix.None;
            if (!IsOn && KeptAwake) return Fix.RestoreSleep;
            return IsOn && Remote.Kind == RemoteKind.NeedsSetup ? Fix.FinishSetup : Fix.None;
        }
    }

    public string Promise
    {
        get
        {
            var battery = $"I turn off by myself at {MinimumBattery}% battery";
            if (!CanTellHeat)
                return battery + (TurnsOffWhenIdle ? " or after an hour without work." : ".") + " This PC doesn't tell me when it gets too hot.";
            return battery + (TurnsOffWhenIdle ? ", after an hour without work," : ",") + " or if I get too hot in your bag.";
        }
    }

    public string? BatteryText => BatteryPercent is int percent ? $"{percent}%{(OnBattery ? "" : ", plugged in")}" : null;
}
