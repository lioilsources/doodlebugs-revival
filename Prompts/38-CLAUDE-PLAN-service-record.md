# Pilot Service Record — ranks, medals, statistics

Status (2026-12-06): **waves 1 (local record, #75) and 1b (rank insignia,
#76) merged; wave 1c (rank on the wire) on `feat/rank-on-wire`.**
Compiled with the licence-free Roslyn
check (0 errors); never run in Unity, no device pass. Wave 2 (Play Games /
Game Center mirror) and wave 3 (cloud save) are open and need owner console
work first (§5).

Numbering: written as plan 37, renumbered to 38 on 2026-12-06 because PR #73
already claims `Prompts/37-CLAUDE-PLAN-telemetry-ugs.md`.

Origin: player feedback from Google Play (e-mail 2026-12-05) asking for
"Google Play achievements and cloud save, medals and decorations, military
service record, player information and statistics, military pilot ranks".
ROADMAP Phase 4 item "Služební záznam pilota", decision D10. The owner chose
(2026-12-05) to build the local record first, with no new SDK.

## 1. Decisions

| # | Decision | Owner |
|---|---|---|
| D1 | Local first: the record lives in `PlayerProfile` (schema v2); store achievements and cloud save only mirror it later | Owner, 2026-12-05 |
| D2 | Points: human kill 10, bot kill by tier 2/4/7/10 (Rookie..Baron), round 2, round won +5, flawless round +3, run won +15 (ROADMAP D10) | Proposed |
| D3 | Ranks: Cadet 0, 2nd Lt 40, Lt 120, Captain 300, Major 700, Lt Col 1500, Colonel 3000, Brigadier General 6000 points. Cosmetic only (ROADMAP §3.4) | Proposed |
| D4 | Ten medals, bronze/silver/gold where counted (§3). Ids are append-only: they become store achievement ids in wave 2 | Proposed |
| D5 | A v1 profile is backfilled silently: kills at the Pilot rate + rounds + wins; medals it already earns are awarded without banners | Proposed |
| D6 | Kills count in solo and LAN rounds, never in the warm-up; own-bomb deaths are not kills | Proposed |

## 2. Files (wave 1)

| File | What |
|---|---|
| `Scripts/Meta/ServiceRecord.cs` | Pure rules: points table, rank thresholds, medal definitions, `Evaluate` (returns new awards), `BackfillPoints` |
| `Scripts/Meta/PlayerProfile.cs` | Schema v2: `Stats` + `runsWon`, `flawlessRounds`, `bestStreak`, `humanKills`, `botKills[4]`, `rams`; new `Record` (points, rank, medals); `Migrate` v1→v2 |
| `Scripts/Meta/ProfileRecorder.cs` | Counts local kills from `PlayerController.KillReported`; commits the round one frame after `OnMatchEnded`; announces awards |
| `Scripts/PlayerController.cs` | `KillReported` static event raised in `SyncKillFeedClientRpc` (every client) |
| `Scripts/UI/ServiceRecordScreen.cs` | MenuCanvas overlay: rank + progress, nine stat rows, 5×2 medal grid, tap = description + progress |
| `Scripts/UI/HangarScreen.cs` | Medal button (48×48) in the hangar top bar and on Home left of the gear; dot while an award is unseen |
| `Scripts/UI/BannerOverlay.cs` | Best fit 20–44 so long localised callouts fit |
| `Scripts/UI/UiSprites.cs` | `Medal` glyph; `RankInsignia(rank)` (wave 1b) |
| `Scripts/GameState/GameSetup.cs` | `ServiceRecordScreen.Create()` |
| `Resources/Localization/*.txt` | 53 keys `record.*`, `rank.*`, `medal.*` in all 45 catalogues |

## 3. Medals

| Key | Counter | Classes |
|---|---|---|
| wings | rounds | 1 |
| victory | kills | 1 / 25 / 150 |
| ace | best streak (kills without dying, spans rounds in a session) | 3 / 5 / 10 |
| untouchable | rounds won with 0 deaths | 1 / 10 / 50 |
| campaign | rounds | 10 / 100 / 500 |
| champion | runs won | 1 / 5 / 25 |
| baron | Baron-tier bot kills | 1 / 10 / 50 |
| squadron | LAN rounds | 1 / 25 / 100 |
| nerve | kills by Rammed / Slammed | 1 / 10 / 50 |
| service | seconds in the air | 1 h / 10 h / 50 h |

## 4. Seams worth knowing

- **Round-ending kill ordering.** The kill that reaches `KillTarget` scores
  inside `AddScore` → `OnScoreChanged` → `EndRound`, so `SyncMatchEndClientRpc`
  leaves the server before that kill's `SyncKillFeedClientRpc`. On clients
  the decisive kill arrives after `OnMatchEnded`. `ProfileRecorder` therefore
  commits the round in a coroutine one frame later and accepts kills until
  then (`_acceptKills`).
- **Run won** = the local plane won the round that set `IsRunOver`.
- **Four channels** per award: `BannerOverlay` (visual + text),
  `SfxManager.PlayConfirm`, `Haptic(Success)`, telemetry `rank_up` /
  `medal_earned`. Banners start 1.2 s after round end, 2.4 s apart.
- Telemetry: `service_points {points,total,rank}`, `rank_up {rank}`,
  `medal_earned {medal,tier}`, `service_record_open {rank,medals}`.

## 5. Open (later waves)

- **Wave 2 - Play Games + Game Center (ROADMAP Phase 6).** Owner first:
  create the 10 medals × classes as achievements in Play Console and App
  Store Connect (ids = `medal_<key>_<class>`), enable Game Center capability.
  Then: Google Play Games plugin + EDM4U, `Social.localUser` / GameKit
  silent sign-in, `ServiceRecord.Evaluate` results → report, plus a resync
  of every stored medal on the first successful sign-in.
- **Wave 3 - cloud save (ROADMAP Phase 5).** Owner first: link the UGS
  project (cloud project id). Then: `com.unity.services.core`,
  `authentication` (anonymous), `cloudsave`; save `profile.json` on the same
  save points, merge on load by max of every counter.
- Rank on the results / podium lines: they are plain `GameHUD` text and
  `GameHUD` stops growing (ROADMAP §3.9); wait for the results sequence of
  Phase 2 to move into its own class.

### Wave 1b - rank insignia (merged in #76)

Procedural glyphs in `UiSprites.RankInsignia(rank)`, our own system (no real
army's insignia): Cadet = chevron, 2nd Lt / Lt / Captain = 1 / 2 / 3 diamond pips (bars read as a
menu or pause icon on a button),
Major / Lt Col / Colonel = 1 / 2 / 3 stars, Brigadier General = a star in an
open wreath. Shown left of the rank name on the record screen and as the
icon of the record button (hangar top bar, Home); `MarkUnseen` now fires on
every award so a promotion swaps the button glyph at once.

### Wave 1c - rank on the wire (on `feat/rank-on-wire`)

`PlayerController.NetRank` (`sbyte`, -1 = unknown, owner-write: cosmetic,
a forged rank buys nothing). `PlayerController.PublishLocalRank()` writes
the profile rank to every human plane the device owns, on spawn and after
`ProfileRecorder` evaluates a round. The hangar roster draws the insignia
on a 20 px chip over the plane thumbnail's corner (no width cost with four
pilots); bots and unknown ranks show none. Adding a NetworkVariable changes
the spawn payload: mixed-version LAN parties are not supported anyway.

## 6. Verification

1. Roslyn compile check (CLAUDE memory) - done, 0 errors.
2. `python3 tools/l10n/check_catalogues.py` - 0 errors.
3. Editor: delete `profile.json`, play a solo round with a kill: banner
   PILOT'S WINGS, then VICTORY MEDAL (BRONZE); record screen shows 1 kill,
   points 2+4(+5), the dot on the medal button clears on open.
4. Editor with a v1 `profile.json` (kills 30, rounds 12): opens as v2, no
   banners, Victory bronze + silver, Campaign bronze, rank from backfill.
5. ParrelSync LAN: the client's last kill of a round is counted (ordering
   seam above); warm-up kills are not.
6. Device: record screen on an iPhone mini - no text under 12 pt, nothing
   clipped in de / ru / ja.
7. Wave 1b: all eight insignia readable at 36 px on the record button in
   every UI theme (Flight Lab or a hand-edited `record.points`).
8. Wave 1c, ParrelSync: the clone's roster pill shows the host's insignia
   and vice versa; a promotion appears in the next hangar.
