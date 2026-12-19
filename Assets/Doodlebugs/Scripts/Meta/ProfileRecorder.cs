using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Feeds <see cref="PlayerProfile"/> from the round flow on THIS device
/// (Prompts/27 WP2). Listens to <see cref="MatchManager.OnMatchEnded"/>, which
/// fires on every client, and reads the replicated score table - no server
/// involvement, so LAN clients keep their own stats too. Also the profile's
/// background save point (<see cref="OnApplicationPause"/>), and the
/// per-device round telemetry (Prompts/27 §11: round_start, round_end,
/// time_to_first_shot). Created at runtime, no scene wiring.
///
/// Service record (Prompts/38): kills are read from the kill feed
/// (<see cref="PlayerController.KillReported"/>, every client) so the victim's
/// tier is known; they are held for the round and committed with the stats at
/// round end, then <see cref="ServiceRecord.Evaluate"/> announces promotions
/// and medals.
/// </summary>
public class ProfileRecorder : MonoBehaviour
{
    private static ProfileRecorder _instance;
    private MatchManager _match;
    private ScoreManager _score;
    private static bool _firstShotLogged;
    private static bool _roundRunning;

    // This round's service-record counters, committed at round end (a quit
    // drops them together with the round's stats).
    private int _roundHumanKills, _roundRams, _roundPoints, _roundBestStreak;
    private bool _acceptKills;
    private readonly int[] _roundBotKills = new int[BotTier.Count];
    // Kills in a row per local plane (participant id); spans rounds, ends on death or session end.
    private readonly Dictionary<ulong, int> _streaks = new Dictionary<ulong, int>();

    /// <summary>Seconds after round end before the first award banner (the
    /// results title lands first), and between banners.</summary>
    private const float AwardDelay = 1.2f, AwardGap = 2.4f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject(nameof(ProfileRecorder));
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<ProfileRecorder>();
        // Load now, at boot: one small file, far off the 15-second budget,
        // and it keeps the first round end from paying for the read.
        _ = PlayerProfile.Current;
    }

    private void Update()
    {
        // MatchManager is a scene object; bind once it exists.
        if (_score == null && ScoreManager.Instance != null)
        {
            _score = ScoreManager.Instance;
            _score.OnMatchStarted += HandleRoundStarted;
        }
        if (_match != null) return;
        _match = MatchManager.Instance;
        if (_match != null)
        {
            _match.OnMatchEnded += HandleMatchEnded;
            _match.OnSessionReset += HandleSessionReset;
        }
    }

    private void OnEnable() => PlayerController.KillReported += HandleKill;
    private void OnDisable() => PlayerController.KillReported -= HandleKill;

    private static string Mode =>
        MatchManager.Instance != null && MatchManager.Instance.IsSoloSession ? "solo" : "party";

    private static int BotCount()
    {
        int n = 0;
        foreach (var p in PlayerController.All) if (p.IsCombatBot) n++;
        return n;
    }

    private static int BotTierNow()
    {
        foreach (var p in PlayerController.All) if (p.IsCombatBot) return p.NetBotTier.Value;
        return -1;
    }

    private static string LocalWeapon()
    {
        foreach (var p in PlayerController.All)
        {
            if (!p.IsOwner || p.IsBot) continue;
            var shooting = p.GetComponent<Shooting>();
            if (shooting != null) return shooting.CurrentWeapon.Type.ToString();
        }
        return "?";
    }

    private static string Arena => BackgroundManager.Instance != null ? BackgroundManager.Instance.CurrentArenaKey : "?";

    private void HandleRoundStarted()
    {
        _roundRunning = true;
        _acceptKills = true;
        ResetRoundRecord();
        Telemetry.Log("round_start", ("mode", Mode), ("bots", BotCount()), ("tier", BotTierNow()),
            ("arena", Arena), ("weapon", LocalWeapon()));
    }

    /// <summary>This device's first shot since launch (the 15-second rule's
    /// measurement). Called by Shooting for human planes only.</summary>
    public static void ReportLocalShot()
    {
        if (_firstShotLogged) return;
        _firstShotLogged = true;
        Telemetry.Log("time_to_first_shot", ("seconds", Mathf.Round(Time.realtimeSinceStartup * 10f) / 10f), ("mode", Mode));
    }

    /// <summary>The player left a running solo round from the HOME button.</summary>
    public static void LogRoundQuit()
    {
        if (!_roundRunning) return;
        _roundRunning = false;
        var score = ScoreManager.Instance;
        CountLocal(score, out int kills, out int deaths, out _);
        Telemetry.Log("round_end", ("result", "quit"), ("kills", kills), ("deaths", deaths),
            ("duration", score != null ? Mathf.RoundToInt(score.MatchTime) : 0), ("weapon", LocalWeapon()),
            ("arena", Arena), ("mode", Mode), ("tier", BotTierNow()));
    }

    private static void CountLocal(ScoreManager score, out int kills, out int deaths, out int rows)
    {
        kills = deaths = rows = 0;
        if (score == null) return;
        foreach (var entry in score.AllStats)
        {
            ScoreManager.ParsePlayerId(entry.Key, out ulong clientId, out int idx);
            if (!IsLocalHumanRow(clientId, idx)) continue;
            kills += entry.Value.Kills;
            deaths += entry.Value.Deaths;
            rows++;
        }
    }

    private void OnDestroy()
    {
        if (_match != null)
        {
            _match.OnMatchEnded -= HandleMatchEnded;
            _match.OnSessionReset -= HandleSessionReset;
        }
        if (_score != null) _score.OnMatchStarted -= HandleRoundStarted;
        PlayerProfile.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) PlayerProfile.Save();
    }

    private void OnApplicationQuit() => PlayerProfile.Save();

    /// <summary>A score row that belongs to a human on this device.</summary>
    public static bool IsLocalHumanRow(ulong clientId, int localPlayerIndex)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || clientId != nm.LocalClientId) return false;
        return !PlayerController.IsAnyBotIdentity(localPlayerIndex);
    }

    private void HandleMatchEnded(MatchManager.MatchResult result) => StartCoroutine(CommitRound(result));

    // One frame late: the kill that ends a round scores on the server inside
    // the same call that ends it, so the match-end RPC goes out before that
    // kill's feed RPC - the decisive kill reaches HandleKill after OnMatchEnded.
    private IEnumerator CommitRound(MatchManager.MatchResult result)
    {
        yield return null;
        _acceptKills = false;
        var score = ScoreManager.Instance;
        if (score == null) yield break;

        var profile = PlayerProfile.Current;
        CountLocal(score, out int kills, out int deaths, out int rows);
        _roundRunning = false;
        // A device with no plane in the table (still parked in a late-join
        // hangar) did not play this round.
        if (rows == 0) { ResetRoundRecord(); yield break; }

        bool won = IsLocalHumanRow(result.WinnerClientId, result.WinnerLocalPlayerIndex);
        bool solo = _match != null && _match.IsSoloSession;
        Telemetry.Log("round_end", ("result", won ? "won" : "lost"), ("kills", kills), ("deaths", deaths),
            ("duration", Mathf.RoundToInt(score.MatchTime)), ("weapon", LocalWeapon()), ("arena", Arena),
            ("mode", solo ? "solo" : "party"), ("tier", BotTierNow()));

        profile.stats.kills += kills;
        profile.stats.deaths += deaths;
        profile.stats.rounds++;
        if (won) profile.stats.roundsWon++;
        if (solo) profile.stats.soloRounds++;
        else profile.stats.lanRounds++;
        profile.stats.playSeconds += score.MatchTime;

        // Service record (Prompts/38). A round that ends the run was won by
        // the run winner, so the run is ours exactly when this round is.
        bool flawless = won && deaths == 0;
        bool runWon = won && _match != null && _match.IsRunOver;
        var s = profile.stats;
        s.humanKills += _roundHumanKills;
        s.rams += _roundRams;
        for (int t = 0; t < _roundBotKills.Length; t++) s.botKills[t] += _roundBotKills[t];
        s.bestStreak = Mathf.Max(s.bestStreak, _roundBestStreak);
        if (flawless) s.flawlessRounds++;
        if (runWon) s.runsWon++;
        int points = _roundPoints + ServiceRecord.PointsPerRound
            + (won ? ServiceRecord.PointsPerRoundWon : 0)
            + (flawless ? ServiceRecord.PointsPerFlawlessRound : 0)
            + (runWon ? ServiceRecord.PointsPerRunWon : 0);
        profile.record.points += points;
        ResetRoundRecord();

        PlayerProfile.MarkFirstSuccess();
        PlayerProfile.MarkDirty();
        var awards = ServiceRecord.Evaluate(profile);
        PlayerProfile.Save();
        PlayerController.PublishLocalRank();   // party sees a promotion in the next hangar

        Telemetry.Log("service_points", ("points", points), ("total", profile.record.points), ("rank", profile.record.rank));
        if (awards.Count > 0) StartCoroutine(Announce(awards));
        // A win with no medal to announce: the moment to ask for a rating
        // (Prompts/39). A medal popup would sit under the system dialog.
        else if (won) StoreReview.OnRoundWon();
    }

    // --- service record (Prompts/38) ------------------------------------------------

    private void ResetRoundRecord()
    {
        _roundHumanKills = _roundRams = _roundPoints = _roundBestStreak = 0;
        System.Array.Clear(_roundBotKills, 0, _roundBotKills.Length);
    }

    private void HandleSessionReset()
    {
        ResetRoundRecord();
        _acceptKills = false;
        _streaks.Clear();
    }

    /// <summary>Every death on every client (the kill-feed RPC). Only round
    /// deaths count (the warm-up is scoreless); a late joiner that missed the
    /// round start counts from the battle phase.</summary>
    private void HandleKill(PlayerController victim, ulong killerClientId, int killerLocalIdx,
        bool hasKiller, KillCause cause)
    {
        if (victim == null || victim.IsWarmupBot) return;
        if (_match == null) return;
        if (!_acceptKills && _match.Phase != MatchManager.GamePhase.Battle) return;

        // A local plane went down: its streak ends.
        if (IsLocalHumanRow(victim.OwnerClientId, victim.LocalPlayerIndex))
            _streaks.Remove(MatchManager.ParticipantId(victim.OwnerClientId, victim.LocalPlayerIndex));

        if (!hasKiller || !IsLocalHumanRow(killerClientId, killerLocalIdx)) return;
        if (killerClientId == victim.OwnerClientId && killerLocalIdx == victim.LocalPlayerIndex) return;   // own bomb

        if (victim.IsCombatBot)
        {
            int tier = Mathf.Clamp(victim.NetBotTier.Value, 0, BotTier.Count - 1);
            _roundBotKills[tier]++;
            _roundPoints += ServiceRecord.BotKillPoints(tier);
        }
        else
        {
            _roundHumanKills++;
            _roundPoints += ServiceRecord.PointsPerHumanKill;
        }
        if (cause == KillCause.Rammed || cause == KillCause.Slammed) _roundRams++;

        ulong killer = MatchManager.ParticipantId(killerClientId, killerLocalIdx);
        _streaks.TryGetValue(killer, out int streak);
        _streaks[killer] = ++streak;
        _roundBestStreak = Mathf.Max(_roundBestStreak, streak);
    }

    /// <summary>Four channels per award (ROADMAP §3.3): banner (visual + text),
    /// sound, haptic, and the analytics event.</summary>
    private IEnumerator Announce(List<ServiceRecord.Award> awards)
    {
        yield return new WaitForSecondsRealtime(AwardDelay);
        foreach (var a in awards)
        {
            if (a.IsPromotion)
            {
                Telemetry.Log("rank_up", ("rank", a.Rank));
                BannerOverlay.Show(Loc.F("record.promoted", Loc.Upper(ServiceRecord.RankName(a.Rank))), UiTheme.Highlight);
            }
            else
            {
                var m = a.Medal;
                Telemetry.Log("medal_earned", ("medal", m.Key), ("tier", a.MedalClass));
                string name = Loc.Upper(ServiceRecord.MedalName(m));
                string text = m.Classes == 1 ? Loc.F("record.medal_banner", name)
                    : Loc.F("record.medal_banner_class", name, Loc.Upper(ServiceRecord.ClassName(a.MedalClass, m.Classes)));
                BannerOverlay.Show(text, ServiceRecord.ClassColor(a.MedalClass, m.Classes));
            }
            SfxManager.PlayConfirm();
            SfxManager.Haptic(HapticKind.Success);
            ServiceRecordScreen.MarkUnseen();
            yield return new WaitForSecondsRealtime(AwardGap);
        }
    }
}
