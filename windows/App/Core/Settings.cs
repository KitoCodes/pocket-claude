using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace PocketClaude;

/// The person's choices, kept in one small file.
sealed class Settings
{
    private readonly string path;
    private readonly Dictionary<string, object> values;

    public Settings(string path)
    {
        this.path = path;
        values = Load(path) ?? new Dictionary<string, object>();
    }

    private static Dictionary<string, object>? Load(string path)
    {
        try { return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(SafeFile.Read(path) ?? "{}"); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { return null; }
    }

    /// null until you pick one. Claude can change files in it, so it must be your choice.
    public string? Folder { get => Get<string>("folder"); set => Set("folder", value); }
    public int MinimumBattery { get => Safety.MinimumBattery(GetValue<int>("minimumBattery") ?? 0); set => Set("minimumBattery", value); }
    public bool TurnsOffWhenIdle { get => GetValue<bool>("turnsOffWhenIdle") ?? true; set => Set("turnsOffWhenIdle", value); }
    public bool ShowsWindowAtStart { get => GetValue<bool>("showsWindowAtStart") ?? true; set => Set("showsWindowAtStart", value); }
    public bool WelcomeSeen { get => GetValue<bool>("welcomeSeen") ?? false; set => Set("welcomeSeen", value); }
    public Theme Theme { get => Choice("theme", Theme.Mint); set => Set("theme", value.ToString()); }
    public Appearance Appearance { get => Choice("appearance", Appearance.Automatic); set => Set("appearance", value.ToString()); }

    /// Whether this PC stayed awake with its lid closed, the last time that was seen. null when it wasn't.
    public bool? StayedAwake(bool onBattery) => GetValue<bool>(StayedKey(onBattery));
    public void SetStayedAwake(bool onBattery, bool stayed) => Set(StayedKey(onBattery), stayed);
    private static string StayedKey(bool onBattery) => onBattery ? "stayedAwakeOnBattery" : "stayedAwakePluggedIn";

    private T? Get<T>(string key) where T : class => values.TryGetValue(key, out var value) ? value as T : null;
    private T? GetValue<T>(string key) where T : struct => values.TryGetValue(key, out var value) && value is T good ? good : null;
    private T Choice<T>(string key, T other) where T : struct =>
        Enum.TryParse<T>(Get<string>(key), out var choice) && Enum.IsDefined(typeof(T), choice) ? choice : other;

    private void Set(string key, object? value)
    {
        if (value == null) values.Remove(key); else values[key] = value;
        try { SafeFile.Write(path, new JavaScriptSerializer().Serialize(values)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // the choice still counts until you quit
    }
}

/// The laptop's colour when it is ready and when it is asleep. Blue always means "getting ready" and orange always
/// means "I need help", so no theme may look like those two: someone could close the lid too early.
enum Theme { Mint, Lime, Lavender, Rose }

enum Appearance { Automatic, Light, Dark }
