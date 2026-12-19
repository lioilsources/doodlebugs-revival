using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// The local player's persistent state (ROADMAP Phase 0, Prompts/27 WP2): one
/// JSON file in <see cref="Application.persistentDataPath"/>, loaded once on
/// first access and saved atomically (write <c>profile.json.tmp</c>, then
/// replace). Never throws on a bad file: an unreadable profile is renamed to
/// <c>profile.json.bad</c> and a fresh one starts.
///
/// Per device, not per player: couch seats on one desktop share it. Save
/// points are round end (<see cref="ProfileRecorder"/>), settings changes and
/// the app going to the background.
/// </summary>
public static class PlayerProfile
{
    public const int SchemaVersion = 2;   // v2: service record (Prompts/38)
    public const string FileName = "profile.json";

    /// <summary>Lifetime counters of the local planes.</summary>
    [Serializable]
    public class Stats
    {
        public int kills;
        public int deaths;
        public int rounds;
        public int roundsWon;
        public int soloRounds;
        public int lanRounds;
        public float playSeconds;

        // v2 (Prompts/38) - counted from the kill feed on this device
        public int runsWon;
        /// <summary>Rounds won without a single death.</summary>
        public int flawlessRounds;
        /// <summary>Most kills in a row without being shot down (spans rounds).</summary>
        public int bestStreak;
        public int humanKills;
        /// <summary>Kills of combat bots per tier (Rookie, Pilot, Ace, Baron).</summary>
        public int[] botKills = new int[BotTier.Count];
        /// <summary>Kills by ramming or slamming the enemy into the ground.</summary>
        public int rams;
    }

    /// <summary>One earned medal: key from ServiceRecord.Medals, class 1..3.</summary>
    [Serializable]
    public class MedalState
    {
        public string key;
        public int cls;
    }

    /// <summary>Service record (Prompts/38): points, rank reached, medals.</summary>
    [Serializable]
    public class Record
    {
        public int points;
        /// <summary>Highest rank announced; ServiceRecord.Evaluate keeps it in step.</summary>
        public int rank;
        public List<MedalState> medals = new List<MedalState>();
    }

    [Serializable]
    public class Settings
    {
        public int controlScheme = (int)ControlScheme.Pointer;   // POINT, Prompts/28 D4
        /// <summary>False until the player picked a scheme (the default is not a choice).</summary>
        public bool controlSchemeSaved;
        public bool analyticsOptOut;
    }

    [Serializable]
    public class Solo
    {
        /// <summary>Quick-play bot tier (Prompts/27 S4), 0 = Rookie.</summary>
        public int tier;
        /// <summary>Most recent solo rounds, oldest first: 1 = won, 0 = lost.</summary>
        public List<int> lastResults = new List<int>();
    }

    /// <summary>Store rating request state (Prompts/39, <see cref="StoreReview"/>).</summary>
    [Serializable]
    public class Review
    {
        /// <summary>Unix seconds (UTC); 0 = not stamped yet.</summary>
        public long installedAt;
        public int activeDays;
        /// <summary>Local calendar day number of the last active day.</summary>
        public int lastActiveDay;
        public string version;
        public int versionActiveDays;
        /// <summary>Unix seconds of the last logged exception; 0 = none.</summary>
        public long lastErrorAt;
        /// <summary>Unix seconds of every request sent.</summary>
        public List<long> requests = new List<long>();
    }

    [Serializable]
    public class Data
    {
        public int schemaVersion = SchemaVersion;
        public Stats stats = new Stats();
        public Settings settings = new Settings();
        public Solo solo = new Solo();
        public Record record = new Record();
        public Review review = new Review();
        /// <summary>Unix seconds (UTC) of the first finished round; 0 = none yet.
        /// Gates analytics start and, later, permission prompts.</summary>
        public long firstSuccessAt;
    }

    public const int LastResultsKept = 10;

    private static Data _data;
    private static bool _dirty;

    /// <summary>The loaded profile (loads on first access).</summary>
    public static Data Current
    {
        get
        {
            if (_data == null) Load();
            return _data;
        }
    }

    public static bool HasFirstSuccess => Current.firstSuccessAt != 0;

    /// <summary>Raised after <see cref="Current"/> changed and was saved.</summary>
    public static event Action Saved;

    private static string PathOf(string suffix = "") =>
        Path.Combine(Application.persistentDataPath, FileName + suffix);

    /// <summary>Marks the profile changed; <see cref="Save"/> writes it.</summary>
    public static void MarkDirty() => _dirty = true;

    /// <summary>Stamps the first finished round (idempotent).</summary>
    public static void MarkFirstSuccess()
    {
        if (Current.firstSuccessAt != 0) return;
        Current.firstSuccessAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _dirty = true;
    }

    /// <summary>Appends a solo round result to the rolling window.</summary>
    public static void PushSoloResult(bool won)
    {
        var list = Current.solo.lastResults;
        list.Add(won ? 1 : 0);
        while (list.Count > LastResultsKept) list.RemoveAt(0);
        _dirty = true;
    }

    public static void Load()
    {
        string path = PathOf();
        string tmp = PathOf(".tmp");
        // A crash between "delete old" and "move new" in the fallback save
        // path leaves only the tmp file - it is complete, so take it.
        if (!File.Exists(path) && File.Exists(tmp))
        {
            try { File.Move(tmp, path); } catch (Exception e) { Debug.LogWarning($"[Profile] tmp recovery failed: {e.Message}"); }
        }

        if (!File.Exists(path))
        {
            _data = new Data();
            ImportLegacyPrefs(_data);
            _dirty = true;
            Save();
            return;
        }

        try
        {
            var json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new InvalidDataException("empty profile");
            if (data.schemaVersion > SchemaVersion)
                throw new InvalidDataException($"profile from a newer build (v{data.schemaVersion})");
            Migrate(data);
            Sanitize(data);
            _data = data;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Profile] Unreadable {path}: {e.Message} - starting fresh");
            try
            {
                string bad = PathOf(".bad");
                if (File.Exists(bad)) File.Delete(bad);
                File.Move(path, bad);
            }
            catch (Exception moveError) { Debug.LogWarning($"[Profile] Could not keep the bad file: {moveError.Message}"); }

            _data = new Data();
            ImportLegacyPrefs(_data);
            _dirty = true;
            Save();
            Telemetry.Log("profile_reset", ("reason", e.GetType().Name));
        }
    }

    /// <summary>Writes the profile if anything changed since the last save.</summary>
    public static void Save()
    {
        if (_data == null || !_dirty) return;
        string path = PathOf();
        string tmp = PathOf(".tmp");
        try
        {
            File.WriteAllText(tmp, JsonUtility.ToJson(_data, true));
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, null); }
                catch (PlatformNotSupportedException) { File.Delete(path); File.Move(tmp, path); }
            }
            else
            {
                File.Move(tmp, path);
            }
            _dirty = false;
            Saved?.Invoke();
        }
        catch (Exception e)
        {
            // Full disk, sandbox hiccup: keep playing, retry on the next save point.
            Debug.LogWarning($"[Profile] Save failed: {e.Message}");
        }
    }

    // One step per schema bump, oldest first. Files written before
    // schemaVersion existed deserialize as 0 and take every step.
    private static void Migrate(Data data)
    {
        if (data.schemaVersion >= SchemaVersion) return;
        Sanitize(data);
        if (data.schemaVersion < 2)
        {
            // v2: service record. Backfill points from the v1 counters and
            // award what they already earn, silently (no banner at boot).
            data.record.points = ServiceRecord.BackfillPoints(data.stats);
            ServiceRecord.Evaluate(data);
        }
        data.schemaVersion = SchemaVersion;
        _dirty = true;
    }

    // JsonUtility leaves missing objects null when the file omits them.
    private static void Sanitize(Data data)
    {
        data.stats ??= new Stats();
        data.settings ??= new Settings();
        data.solo ??= new Solo();
        data.solo.lastResults ??= new List<int>();
        data.record ??= new Record();
        data.record.medals ??= new List<MedalState>();
        data.review ??= new Review();
        data.review.requests ??= new List<long>();
        if (data.stats.botKills == null || data.stats.botKills.Length != BotTier.Count)
        {
            var kills = new int[BotTier.Count];
            if (data.stats.botKills != null)
                Array.Copy(data.stats.botKills, kills, Mathf.Min(kills.Length, data.stats.botKills.Length));
            data.stats.botKills = kills;
        }
    }

    // PlayerPrefs settings that predate the profile (Prompts/26).
    // IAPManager's purchase cache stays in PlayerPrefs until Phase 4.
    private static void ImportLegacyPrefs(Data data)
    {
        try
        {
            if (PlayerPrefs.HasKey(ControlSettings.SchemeKey))
            {
                data.settings.controlScheme = PlayerPrefs.GetInt(ControlSettings.SchemeKey, (int)ControlScheme.Pointer);
                data.settings.controlSchemeSaved = true;
            }
        }
        catch (Exception e) { Debug.LogWarning($"[Profile] Legacy prefs import failed: {e.Message}"); }
    }

#if UNITY_EDITOR
    /// <summary>Editor/test hook: forget the in-memory copy so the next access reloads.</summary>
    public static void ForgetLoaded() { _data = null; _dirty = false; }
#endif
}
