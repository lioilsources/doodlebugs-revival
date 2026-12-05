using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The pilot's service record (Prompts/37): service points, ranks and medals
/// over <see cref="PlayerProfile"/>. Pure rules - no UI, no networking.
/// Purely cosmetic: nothing here unlocks anything gameplay-relevant
/// (ROADMAP §3.4). The local definitions are the single source; Game Center /
/// Play Games (Phase 6) only mirror the medals.
///
/// Ids (rank index, medal key) are stored in profile.json and will be the
/// store achievement ids: append-only, never renamed.
/// </summary>
public static class ServiceRecord
{
    // --- service points (Prompts/37 D2, ROADMAP D10) ---------------------------------

    public const int PointsPerHumanKill = 10;
    /// <summary>Per bot tier (Rookie, Pilot, Ace, Baron): farming Rookies is slow.</summary>
    public static readonly int[] PointsPerBotKill = { 2, 4, 7, 10 };
    public const int PointsPerRound = 2;
    public const int PointsPerRoundWon = 5;
    public const int PointsPerFlawlessRound = 3;
    public const int PointsPerRunWon = 15;

    public static int BotKillPoints(int tier) =>
        PointsPerBotKill[Mathf.Clamp(tier, 0, PointsPerBotKill.Length - 1)];

    // --- ranks -----------------------------------------------------------------------

    /// <summary>Points needed for rank N; the name is Loc key "rank.N".</summary>
    public static readonly int[] RankThresholds = { 0, 40, 120, 300, 700, 1500, 3000, 6000 };

    public static int RankCount => RankThresholds.Length;

    public static int RankFor(int points)
    {
        int rank = 0;
        for (int i = 1; i < RankThresholds.Length; i++)
            if (points >= RankThresholds[i]) rank = i;
        return rank;
    }

    public static string RankName(int rank) => Loc.T("rank." + Mathf.Clamp(rank, 0, RankCount - 1));

    /// <summary>0..1 progress from the current rank to the next (1 at the top rank).</summary>
    public static float RankProgress(int points)
    {
        int r = RankFor(points);
        if (r >= RankCount - 1) return 1f;
        int from = RankThresholds[r], to = RankThresholds[r + 1];
        return Mathf.Clamp01((points - from) / (float)(to - from));
    }

    // --- medals ----------------------------------------------------------------------

    public sealed class Medal
    {
        /// <summary>Stable id: profile key, Loc keys "medal.KEY" / "medal.KEY.desc".</summary>
        public string Key;
        /// <summary>Bronze, silver, gold (one entry = a single-class medal).</summary>
        public int[] Thresholds;
        /// <summary>The counter the thresholds are measured on.</summary>
        public Func<PlayerProfile.Data, int> Progress;
        /// <summary>Shown value for a threshold ("{0}" in the description); hours for LONG SERVICE.</summary>
        public Func<int, int> Display = v => v;

        public int Classes => Thresholds.Length;

        /// <summary>0 = not earned, 1..Classes = highest class reached.</summary>
        public int ClassFor(PlayerProfile.Data d)
        {
            int value = Progress(d), c = 0;
            for (int i = 0; i < Thresholds.Length; i++)
                if (value >= Thresholds[i]) c = i + 1;
            return c;
        }

        /// <summary>The next threshold to reach, or the last one when complete.</summary>
        public int NextThreshold(int earnedClass) => Thresholds[Mathf.Min(earnedClass, Thresholds.Length - 1)];
    }

    private const int Hour = 3600;

    /// <summary>Append-only. Order = grid order on the record screen.</summary>
    public static readonly Medal[] Medals =
    {
        new Medal { Key = "wings", Thresholds = new[] { 1 }, Progress = d => d.stats.rounds },
        new Medal { Key = "victory", Thresholds = new[] { 1, 25, 150 }, Progress = d => d.stats.kills },
        new Medal { Key = "ace", Thresholds = new[] { 3, 5, 10 }, Progress = d => d.stats.bestStreak },
        new Medal { Key = "untouchable", Thresholds = new[] { 1, 10, 50 }, Progress = d => d.stats.flawlessRounds },
        new Medal { Key = "campaign", Thresholds = new[] { 10, 100, 500 }, Progress = d => d.stats.rounds },
        new Medal { Key = "champion", Thresholds = new[] { 1, 5, 25 }, Progress = d => d.stats.runsWon },
        new Medal { Key = "baron", Thresholds = new[] { 1, 10, 50 }, Progress = d => BotKills(d, 3) },
        new Medal { Key = "squadron", Thresholds = new[] { 1, 25, 100 }, Progress = d => d.stats.lanRounds },
        new Medal { Key = "nerve", Thresholds = new[] { 1, 10, 50 }, Progress = d => d.stats.rams },
        new Medal
        {
            Key = "service", Thresholds = new[] { Hour, 10 * Hour, 50 * Hour },
            Progress = d => Mathf.FloorToInt(d.stats.playSeconds), Display = v => v / Hour,
        },
    };

    public static int BotKills(PlayerProfile.Data d, int tier) =>
        d.stats.botKills != null && tier < d.stats.botKills.Length ? d.stats.botKills[tier] : 0;

    public static string MedalName(Medal m) => Loc.T("medal." + m.Key);
    public static string MedalDescription(Medal m, int threshold) => Loc.F("medal." + m.Key + ".desc", m.Display(threshold));
    public static string ClassName(int medalClass, int classes) =>
        medalClass <= 0 ? Loc.T("record.not_earned")
        : classes == 1 ? Loc.T("record.awarded")
        : Loc.T("record.class." + medalClass);

    /// <summary>Bronze / silver / gold; single-class medals are gold.</summary>
    public static Color ClassColor(int medalClass, int classes)
    {
        if (medalClass <= 0) return new Color(0.5f, 0.5f, 0.5f, 0.45f);
        if (classes == 1) medalClass = 3;
        return medalClass switch
        {
            1 => new Color(0.80f, 0.50f, 0.20f),
            2 => new Color(0.78f, 0.80f, 0.84f),
            _ => new Color(0.93f, 0.73f, 0.14f),
        };
    }

    public static int StoredClass(PlayerProfile.Data d, string key)
    {
        foreach (var m in d.record.medals) if (m.key == key) return m.cls;
        return 0;
    }

    // --- evaluation ------------------------------------------------------------------

    public struct Award
    {
        public bool IsPromotion;
        public int Rank;          // promotion: the new rank
        public Medal Medal;       // medal: which one
        public int MedalClass;    // medal: the class reached
    }

    /// <summary>Brings rank and medals in line with the counters and returns
    /// what was newly earned (promotion first, then medals in grid order).
    /// Marks the profile dirty when anything changed; the caller saves.</summary>
    public static List<Award> Evaluate(PlayerProfile.Data d)
    {
        var awards = new List<Award>();
        int rank = RankFor(d.record.points);
        if (rank > d.record.rank)
            awards.Add(new Award { IsPromotion = true, Rank = rank });
        if (rank != d.record.rank)
        {
            d.record.rank = rank;
            PlayerProfile.MarkDirty();
        }

        foreach (var m in Medals)
        {
            int now = m.ClassFor(d);
            int stored = StoredClass(d, m.Key);
            if (now <= stored) continue;
            SetStoredClass(d, m.Key, now);
            awards.Add(new Award { Medal = m, MedalClass = now });
            PlayerProfile.MarkDirty();
        }
        return awards;
    }

    private static void SetStoredClass(PlayerProfile.Data d, string key, int cls)
    {
        foreach (var m in d.record.medals)
        {
            if (m.key != key) continue;
            m.cls = cls;
            return;
        }
        d.record.medals.Add(new PlayerProfile.MedalState { key = key, cls = cls });
    }

    /// <summary>Points a v1 profile earned before the record existed: kills
    /// with an unknown victim count at the Pilot-tier rate.</summary>
    public static int BackfillPoints(PlayerProfile.Stats s) =>
        s.kills * PointsPerBotKill[1] + s.rounds * PointsPerRound + s.roundsWon * PointsPerRoundWon;
}
