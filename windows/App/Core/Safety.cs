using System;
using System.Linq;

namespace PocketClaude;

/// Unknown means this PC doesn't tell Windows how hot it is.
enum Heat { Unknown, Fine, TooHot }

sealed class PowerReading
{
    /// null when the PC has no battery or it can't be read.
    public int? BatteryPercent;
    public bool OnBattery;
    /// null when Windows doesn't know of a lid.
    public bool? LidClosed;
    public Heat Heat;
}

static class Safety
{
    public const int DefaultMinimumBattery = 15;
    public static readonly int[] BatteryChoices = { 10, 15, 20, 30, 50 };

    /// A saved value that isn't one of the choices could switch the protection off, so ignore it.
    public static int MinimumBattery(int saved) => BatteryChoices.Contains(saved) ? saved : DefaultMinimumBattery;

    /// Why Pocket Claude must not keep the PC awake right now, or null if it is safe.
    /// Heat only counts with the lid closed: an open PC on a desk can cool itself.
    public static string? ReasonToStop(PowerReading power, int minimumBattery = DefaultMinimumBattery)
    {
        if (power.OnBattery && power.BatteryPercent is not int) return "I can't read the battery. Plug in.";
        if (power.OnBattery && power.BatteryPercent is int percent && percent <= minimumBattery)
            return $"Battery is at {percent}%. Charge above {minimumBattery}% or plug in.";
        if (power.LidClosed != false && power.Heat == Heat.TooHot) return "Your PC got too hot with the lid closed.";
        return null;
    }
}

static class Retry
{
    /// 5, 10, 20, 40, then every 60 seconds.
    public static double DelaySeconds(int failures) => Math.Min(60, 5 * Math.Pow(2, Math.Min(Math.Max(failures - 1, 0), 5)));
}

/// A laptop slows itself down for a moment all the time. Only heat that stays counts.
sealed class HeatWatch
{
    private const int LooksInARow = 3;
    private int hotLooks;

    /// `slowedByHeat` is null when Windows can't tell.
    public Heat Look(bool? slowedByHeat)
    {
        if (slowedByHeat is not bool hot) { hotLooks = 0; return Heat.Unknown; }
        hotLooks = hot ? hotLooks + 1 : 0;
        return hotLooks >= LooksInARow ? Heat.TooHot : Heat.Fine;
    }
}
