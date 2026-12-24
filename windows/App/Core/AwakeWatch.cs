using System;

namespace PocketClaude;

/// SleptOpen is a nap with the lid open: somebody chose Sleep, and that is fine.
enum AwakeNews { None, SleptOpen, FellAsleep, StayedAwake }

/// How far to trust this PC to stay awake with its lid closed, on the power it uses now.
enum Trust { Good, Untested, FellAsleep }

/// Finds out if the PC really stayed awake. Every look is ten seconds after the last one,
/// so a long gap means that the PC, or this app, was asleep in between.
sealed class AwakeWatch
{
    public static readonly TimeSpan Gap = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan Proof = TimeSpan.FromMinutes(20);
    private TimeSpan? last, closedSince;
    private bool wasOnBattery;

    public void Reset() { last = null; closedSince = null; }

    /// `clock` must keep counting during sleep. `lidWasClosed` says if the lid was closed at any time since the last look.
    /// The answer names the power that it happened on.
    public (AwakeNews News, bool OnBattery) Look(TimeSpan clock, bool lidWasClosed, bool onBattery)
    {
        var before = last;
        var batteryBefore = wasOnBattery;
        last = clock;
        wasOnBattery = onBattery;
        if (before is not TimeSpan previous) { closedSince = lidWasClosed ? clock : null; return (AwakeNews.None, onBattery); }
        if (clock - previous >= Gap)
        {
            closedSince = null;
            return (lidWasClosed ? AwakeNews.FellAsleep : AwakeNews.SleptOpen, batteryBefore);
        }
        if (!lidWasClosed || onBattery != batteryBefore) { closedSince = lidWasClosed ? clock : null; return (AwakeNews.None, onBattery); }
        closedSince ??= clock;
        if (clock - closedSince.Value < Proof) return (AwakeNews.None, onBattery);
        closedSince = clock;
        return (AwakeNews.StayedAwake, onBattery);
    }

    /// `stayedAwake` is what was seen earlier on this kind of power, or null.
    /// Windows can end our wish to stay awake on a Modern Standby laptop that runs on battery, so that one needs proof.
    public static Trust TrustIn(bool modernStandby, bool onBattery, bool? stayedAwake) => stayedAwake switch
    {
        false => Trust.FellAsleep,
        true => Trust.Good,
        null => modernStandby && onBattery ? Trust.Untested : Trust.Good,
    };
}
