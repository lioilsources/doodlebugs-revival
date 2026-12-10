using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// The one place events are sent from (ROADMAP Phase 0). Every call logs a
/// line and hands the event to <see cref="UgsTelemetry"/> (UGS Analytics,
/// Prompts/37). Call sites stay as they are; values are normalised here to
/// the four types the Event Manager schema knows (string / int / float /
/// bool), so an enum always arrives as its name.
///
/// A parameter name has ONE type across all events in UGS - keep "arena" a
/// string everywhere, "seconds" a float, and so on (Prompts/37 §4).
/// </summary>
public static class Telemetry
{
    public static void Log(string name, params (string key, object value)[] fields)
    {
        var sb = new StringBuilder("[Telemetry] ").Append(name);
        var clean = new List<KeyValuePair<string, object>>(fields.Length);
        foreach (var (key, value) in fields)
        {
            object v = Normalise(value);
            sb.Append(' ').Append(key).Append('=').Append(v);
            clean.Add(new KeyValuePair<string, object>(key, v));
        }
        Debug.Log(sb.ToString());
        UgsTelemetry.Record(name, clean);
    }

    /// <summary>Settings row "STATS ON / OFF" (S12: anonymous, opt-out, default ON).</summary>
    public static bool Enabled
    {
        get => !PlayerProfile.Current.settings.analyticsOptOut;
        set
        {
            if (Enabled == value) return;
            PlayerProfile.Current.settings.analyticsOptOut = !value;
            PlayerProfile.MarkDirty();
            PlayerProfile.Save();
            UgsTelemetry.SetEnabled(value);
        }
    }

    internal static object Normalise(object value)
    {
        switch (value)
        {
            case null: return "null";
            case string _:
            case int _:
            case float _:
            case bool _:
                return value;
            case long l: return l is >= int.MinValue and <= int.MaxValue ? (object)(int)l : l;
            case uint u: return (int)Math.Min(u, int.MaxValue);
            case ulong ul: return (int)Math.Min(ul, (ulong)int.MaxValue);
            case short s: return (int)s;
            case byte b: return (int)b;
            case double d: return (float)d;
            default: return value.ToString();   // enums, structs
        }
    }
}
