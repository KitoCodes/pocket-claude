using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace PocketClaude;

/// The two Windows settings that Pocket Claude may borrow.
enum SleepSetting { LidClose, SleepAfter }

/// One value of the person's own, from before Pocket Claude changed it.
sealed class SavedValue
{
    public Guid Plan;
    public SleepSetting Setting;
    public bool OnBattery;
    public uint Value;

    public bool IsFor(Guid plan, SleepSetting setting, bool onBattery) => Plan == plan && Setting == setting && OnBattery == onBattery;
}

/// How those values look on disk.
static class SleepBackup
{
    public static string Write(IEnumerable<SavedValue> values) => new JavaScriptSerializer().Serialize(new Dictionary<string, object>
    {
        ["about"] = "Your own lid and sleep settings. Pocket Claude puts them back when it turns off.",
        ["values"] = values.Select(value => new Dictionary<string, object>
        {
            ["plan"] = value.Plan.ToString(), ["setting"] = value.Setting.ToString(), ["onBattery"] = value.OnBattery, ["value"] = (long)value.Value,
        }).ToArray(),
    });

    /// null when the text makes no sense. Guessing could leave a PC awake in a bag.
    public static List<SavedValue>? Read(string? text)
    {
        if (text == null) return null;
        try
        {
            var root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text);
            var list = ((System.Collections.IEnumerable)root["values"]).Cast<Dictionary<string, object>>().Select(one => new SavedValue
            {
                Plan = Guid.Parse((string)one["plan"]),
                Setting = (SleepSetting)Enum.Parse(typeof(SleepSetting), (string)one["setting"]),
                OnBattery = (bool)one["onBattery"],
                Value = Convert.ToUInt32(one["value"], CultureInfo.InvariantCulture),
            }).ToList();
            return list.Count > 0 && list.All(one => Enum.IsDefined(typeof(SleepSetting), one.Setting)) ? list : null;
        }
        catch (Exception) { return null; }
    }
}
