using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Asks the OS store for a rating after a success (Prompts/39). The system
/// draws the stars: iOS <c>Device.RequestStoreReview</c>, Android Google Play
/// In-App Review (<c>Assets/Plugins/Android/DoodlebugsReview.java</c>). No own
/// star dialog, no pre-question, no reward - store rules.
///
/// The request goes out only when every rule holds (same rules as the
/// ol1n_liveops package of the Flutter apps): active on 3+ days, 5+ rounds
/// won, 2+ days since install, a session of 60+ s, no exception for 14 days,
/// 120+ days since the last request, under 3 requests in 365 days, and on a
/// new version only from its second active day. It is called 1.5 s after a
/// won round's results appear (<see cref="ProfileRecorder"/>) - never at
/// start, after a loss or from a button. The Settings RATE button opens the
/// store page instead (<see cref="OpenStorePage"/>).
/// </summary>
public static class StoreReview
{
    public const int MinActiveDays = 3;
    public const int MinRoundsWon = 5;
    public const int MinDaysSinceInstall = 2;
    public const float MinSessionSeconds = 60f;
    public const int ErrorFreeDays = 14;
    public const int MinDaysBetweenRequests = 120;
    public const int MaxRequestsPerYear = 3;
    public const int MinVersionActiveDays = 2;
    public const float DelayAfterWin = 1.5f;

    public const string AppStoreId = "6785406119";

    private const long Day = 24 * 60 * 60;

    private static float _sessionStart;
    private static Runner _runner;

    /// <summary>The store page exists only for the mobile builds.</summary>
    public static bool HasStorePage =>
        Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        _sessionStart = Time.realtimeSinceStartup;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        var go = new GameObject("StoreReview");
        go.hideFlags = HideFlags.HideInHierarchy;
        UnityEngine.Object.DontDestroyOnLoad(go);
        _runner = go.AddComponent<Runner>();
        TouchDay();
    }

    /// <summary>A round this device won just showed its results.</summary>
    public static void OnRoundWon()
    {
        if (_runner != null) _runner.StartCoroutine(RequestLater());
    }

    private static IEnumerator RequestLater()
    {
        yield return new WaitForSecondsRealtime(DelayAfterWin);
        TryRequest();
    }

    private static void TryRequest()
    {
        TouchDay();
        long now = Now;
        string blocker = Blocker(now);
        if (blocker != null)
        {
            Debug.Log($"[StoreReview] not now: {blocker}");
            return;
        }

        var review = PlayerProfile.Current.review;
        review.requests.Add(now);
        PlayerProfile.MarkDirty();
        PlayerProfile.Save();
        Telemetry.Log("review_request", ("rounds_won", PlayerProfile.Current.stats.roundsWon),
            ("active_days", review.activeDays), ("request_count", review.requests.Count));
        Request();
    }

    /// <summary>Why a request would not go out now; null = it would.</summary>
    public static string Blocker(long now)
    {
        if (!HasStorePage) return "no store on this platform";
        var p = PlayerProfile.Current;
        var r = p.review;
        if (r.activeDays < MinActiveDays) return $"active days {r.activeDays}";
        if (p.stats.roundsWon < MinRoundsWon) return $"rounds won {p.stats.roundsWon}";
        if (now - r.installedAt < MinDaysSinceInstall * Day) return "installed too recently";
        if (Time.realtimeSinceStartup - _sessionStart < MinSessionSeconds) return "session too short";
        if (r.lastErrorAt != 0 && now - r.lastErrorAt < ErrorFreeDays * Day) return "recent error";
        if (r.versionActiveDays < MinVersionActiveDays) return "first day on this version";
        int lastYear = 0;
        long last = 0;
        foreach (long t in r.requests)
        {
            if (now - t < 365 * Day) lastYear++;
            if (t > last) last = t;
        }
        if (last != 0 && now - last < MinDaysBetweenRequests * Day) return "asked recently";
        if (lastYear >= MaxRequestsPerYear) return "yearly cap";
        return null;
    }

    private static void Request()
    {
#if UNITY_IOS && !UNITY_EDITOR
        if (!UnityEngine.iOS.Device.RequestStoreReview())
            Debug.LogWarning("[StoreReview] RequestStoreReview returned false");
#elif UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var review = new AndroidJavaClass("com.doodlebugs.review.DoodlebugsReview");
            review.CallStatic("request", activity);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[StoreReview] in-app review failed: {e.Message}");
        }
#else
        Debug.Log("[StoreReview] would ask the store for a rating");
#endif
    }

    /// <summary>Settings RATE: the app's page in the store.</summary>
    public static void OpenStorePage()
    {
        Telemetry.Log("rate_open");
        if (Application.platform == RuntimePlatform.IPhonePlayer)
            Application.OpenURL($"itms-apps://itunes.apple.com/app/id{AppStoreId}?action=write-review");
        else if (Application.platform == RuntimePlatform.Android)
            Application.OpenURL($"market://details?id={Application.identifier}");
        else
            Debug.Log("[StoreReview] no store page on this platform");
    }

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    // Local calendar day: "active on 3 days" means the player's days.
    private static int Today => (int)(DateTime.Now.Date - new DateTime(2000, 1, 1)).TotalDays;

    /// <summary>Counts today as an active day (once) and tracks the version.</summary>
    private static void TouchDay()
    {
        var p = PlayerProfile.Current;
        var r = p.review;
        bool dirty = false;
        if (r.installedAt == 0)
        {
            // Profiles from before this feature: the first finished round is
            // the earliest date we know.
            r.installedAt = p.firstSuccessAt != 0 ? p.firstSuccessAt : Now;
            dirty = true;
        }

        int today = Today;
        bool newDay = r.lastActiveDay != today;
        if (newDay)
        {
            r.lastActiveDay = today;
            r.activeDays++;
            dirty = true;
        }
        string version = Application.version;
        if (r.version != version)
        {
            r.version = version;
            r.versionActiveDays = 1;   // today is its first active day
            dirty = true;
        }
        else if (newDay) r.versionActiveDays++;
        if (!dirty) return;
        PlayerProfile.MarkDirty();
        PlayerProfile.Save();
    }

    private static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Exception) return;
        var r = PlayerProfile.Current.review;
        r.lastErrorAt = Now;
        PlayerProfile.MarkDirty();
    }

    private sealed class Runner : MonoBehaviour
    {
        private float _pausedAt = -1f;

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _pausedAt = Time.realtimeSinceStartup;
                return;
            }
            // Back after a real break = a new session.
            if (_pausedAt >= 0f && Time.realtimeSinceStartup - _pausedAt > 30f)
                _sessionStart = Time.realtimeSinceStartup;
            _pausedAt = -1f;
            TouchDay();
        }
    }
}
