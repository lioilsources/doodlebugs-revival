# 37 - Telemetry backend: UGS Analytics (WP7 of plan 36)

**Status (2026-11-29):** `[wip]`. Code on `feat/telemetry-ugs`; it compiles for iOS, Android and macOS (licence-free check, with the UGS packages built from source). It has not run in Unity or on a device. **It sends nothing until the owner links a UGS project (§2).**

## 1. Decisions

| # | Question | Decision | Who |
|---|---|---|---|
| S12 | Consent model | Anonymous statistics, no prompt at boot, opt-out in Settings ("STATS ON / OFF"), default ON. | owner, 2026-11-29 |
| T1 | When collection starts | At boot, as soon as `UnityServices.InitializeAsync` finishes. Plan 36 said "after the first finished round". There is no prompt to defer, and waiting would lose the drop-off we most want to see (players who quit before the end of round 1). Events from before init wait in a queue of 64. | Claude, owner may revert |
| T2 | STATS OFF | `RequestDataDeletion()`: stops collection and asks UGS to erase what this install sent. Switching back ON starts again. | Claude |
| T3 | Editor | Never sends (`#if UNITY_EDITOR`), so play-mode sessions stay out of the funnel. | Claude |
| T4 | Crash reporting | Not in this PR. On Unity 6 it is the engine's Diagnostics service (Project Settings → Services → Diagnostics), not a package. Switch it on after linking (§2, step 4). | owner |
| T5 | Package | `com.unity.services.analytics` 6.3.0, which pulls in `com.unity.services.core` and `com.unity.modules.unitywebrequest`. Unity resolves them and rewrites `packages-lock.json` on the first open or CI build. | Claude |

## 2. Console checklist, steps 1-8 (2026-12-08)

Everything that waits on a web console, for this plan, PR #72 (IAP) and
plan 38 waves 2-3 (store achievements, cloud save). Claude does the clicking
in the owner's Chrome once the owner has signed in; **the owner signs in,
accepts agreements and confirms anything irreversible** (marked ⚠). Steps
without a console (2, 4) are a commit by Claude - the Unity Editor is not
needed for the project link.

Progress (2026-12-09): **steps 1-3 done.** The existing UGS project
"Doodlebugs" (organisation `lioilgames`) is linked in `ProjectSettings.asset`;
the 45 custom parameters and the 47 custom events of §4 exist in the
`production` environment and are enabled. Step 4: crash reporting is
switched on by hand in `UnityConnectSettings.asset`
(`m_EnableCloudDiagnosticsReporting: 1`) - confirm it in the Editor on the
Mac Mini (Project Settings → Services → Diagnostics), Unity may want the
6.2+ "Diagnostics data" toggle too. The dashboard banner "projects don't
have data settings configured" (Developer Data, per project) is the
owner's call. Step 5 (2026-12-09): the 5 IAPs already exist and are
approved; the 28 Game Center achievements exist (Prepare for Submission,
en + cs, icons from `tools/achievements/generate_icons.py`, 775 points) -
they ship with the next version submitted for review and stay deletable
until then. App Privacy still says "Data Not Collected": it changes the
moment the owner approves the new answers (UGS Analytics + Diagnostics).
Steps 6-8 are open.

| # | Where | What | Unblocks |
|---|---|---|---|
| 1 | cloud.unity.com | Create the project "Doodlebugs Revival" in the owner's organisation; note project id + organisation id | #73, wave 3 |
| 2 | git | Write `cloudProjectId`, `projectName`, `organizationId` into `ProjectSettings/ProjectSettings.asset` and commit (what the Editor's Services → Link would write) | #73 |
| 3 | cloud.unity.com → Analytics | First-run wizard ("SDK 5.0 or later"); Event Manager: every parameter once with its type, then the events of §4 | #73 |
| 4 | git + cloud.unity.com → Diagnostics | `m_EnableCloudDiagnosticsReporting: 1` in `UnityConnectSettings.asset`; check crash reports are on in the dashboard (T4) | crash data |
| 5 | appstoreconnect.apple.com | **App Privacy** from `marketing/appstore.md`; **In-App Purchases**: the 5 non-consumables of #72 (ids and prices in #72); **Game Center**: enable for the app, create the 28 achievements of §2.1. ⚠ Paid Apps agreement + banking/tax = owner only | #72, wave 2 iOS |
| 6 | play.google.com/console | **Data safety** from `marketing/playstore.md`; **In-app products**: the same 5; **Play Games Services**: create the configuration (links a Google Cloud project, OAuth client for `com.ol1n.doodlebugsRevival` with the upload + Play signing SHA-1), the 28 achievements, testers. ⚠ Publishing the Play Games configuration freezes the achievement list (ids can't be deleted) - owner confirms | #72, wave 2 Android |
| 7 | cloud.unity.com | Enable **Authentication** (anonymous) and **Cloud Save** for the project | wave 3 |
| 8 | TestFlight / Firebase build | One round → events in Analytics → Event Browser within ~15 min; sandbox / licence-tester purchase of one pack; restore | sign-off |

Notes:
- Google Play is the company (organisation) account: straight to
  production, no closed-test requirement.
- The UGS project id is not a secret. Apple Team ID, Issuer/Key ids and the
  Play Games OAuth client id are kept out of this repo (public): CI secrets
  or `.env`.
- Play assigns its own achievement ids (`CgkI…`); the mapping
  `medal_<key>_<class>` → Play id goes into a generated
  `GPGSIds`-style resource in wave 2, not into this doc.

### 2.1 Achievements (plan 38, ids = `medal_<key>_<class>`)

28 achievements: `medal_wings_1`, and `_1/_2/_3` (bronze / silver / gold)
for victory, ace, untouchable, campaign, champion, baron, squadron, nerve,
service. Names and descriptions in en + cs from the `medal.*` catalogue
keys (other languages later); icon = the medal glyph tinted per class,
512×512 (Play) / 1024×1024 (Game Center), generated by `tools/achievements/generate_icons.py` (Pillow; also writes
`achievements.json` with ids, points and the en/cs texts for both consoles).
Points (Game Center, 1000 max): bronze 10, silver 25, gold 50, wings 10 →
10 + 9 × 85 = 775.

## 3. Owner: store paperwork (blocks submission, not TestFlight)

- **Privacy policy:** `docs/privacy.html` is updated in this PR and goes live on GitHub Pages when the PR merges. Review the wording; the legal call is yours (S12).
- **Store descriptions:** "no data collection" is now false.
  - The en-* files say "no account" instead.
  - The other 41 languages still carry the translated claim and must be fixed in WP8 before submission.
- App Privacy and Data safety moved to §2 steps 5 and 6.

## 4. Events

`Telemetry.Log` normalises values: an enum becomes its name, long becomes int, and double becomes float. Parameter names have one type across events. Types: **s** = string, **i** = integer, **f** = float, **b** = boolean.

| Event | Parameters |
|---|---|
| `session_start` | ui_language s |
| `boot_mode` | mode s, transport s |
| `boot_practice` | mode s |
| `home_play`, `home_party`, `home_party_cancel`, `settings_open`, `theme_sheet_open`, `flightlab_open` | none |
| `time_to_first_shot` | seconds f, mode s |
| `round_start` | mode s, bots i, tier i, arena s, weapon s |
| `round_end` | result s, kills i, deaths i, duration i, weapon s, arena s, mode s, tier i |
| `solo_tier_change` | from_tier i, to_tier i |
| `bot_added`, `bot_removed` | count i, phase s |
| `lan_pair` | peers i, transport s, role s |
| `coop_lan_fallback` | reason s |
| `nearby_toast` | action s |
| `hangar_open` | hangar_mode s |
| `hangar_tab` | tab s |
| `ready_ms` | ms i |
| `weapon_pick` | weapon s |
| `gadget_pick`, `gadget_use` | gadget s |
| `plane_pick`, `skin_pick` | pick_id i |
| `arena_toggle` | arena_index i, on b |
| `supply_drop` | payload s |
| `supply_drop_end` | outcome s |
| `pickup` | pickup_type s |
| `stall_recover` | result s, seconds f |
| `flight_preset` | preset s, lab_override b |
| `input_scheme_set` | scheme s, source s |
| `input_lean_set` | on b, source s |
| `lean_first_full` | scheme s, bonus_pct i |
| `ui_theme_set` | theme s, source s |
| `profile_reset` | reason s |
| `service_points` | points i, total i, rank i |
| `rank_up` | rank i |
| `medal_earned` | medal s, tier i |
| `service_record_open` | rank i, medals i |
| `iap_view` | product s |
| `iap_purchase` | product s, asked b |
| `iap_fail` | reason s |
| `iap_deferred`, `iap_restore` | none |
| `iap_restore_done` | owned i, delivered i |
| `review_request` (Prompts/39) | rounds_won i, active_days i, request_count i |
| `rate_open` (Prompts/39) | none |

UGS adds its own standard events (`gameStarted`, `gameEnded`, `newPlayer`, `clientDevice`) and fields (platform, version, country).

Renames made to keep one type per parameter:
- `arena_toggle.arena` → `arena_index` (`arena` is the string key elsewhere);
- `solo_tier_change.from/to` → `from_tier/to_tier`;
- `pickup.type` → `pickup_type`;
- `hangar_open.mode` → `hangar_mode` (a different meaning from solo/party);
- `flight_preset.name` → `preset`.
- `plane_pick` / `skin_pick` `.id` → `pick_id`, and `medal_earned.id` → `medal`: UGS refused a
  custom parameter named `id` (2026-12-09), and the two would have had different types anyway.

`time_to_first_shot.seconds` and `round_end.duration` are now numbers instead of strings.

## 5. Files

- `Scripts/Meta/Telemetry.cs`: the facade that normalises values, plus `Telemetry.Enabled` (profile `settings.analyticsOptOut`).
- `Scripts/Meta/UgsTelemetry.cs`: init, queue, start/stop, `CustomEvent`.
- `Scripts/UI/SettingsOverlay.cs`: a STATS ON / OFF toggle in the bottom row, on every platform.
- `settings.stats_on` / `settings.stats_off` in all 45 catalogues.
- `Packages/manifest.json`: `com.unity.services.analytics` 6.3.0.
- `docs/privacy.html`, `marketing/appstore.md`, `marketing/playstore.md`, the en-* store descriptions.

## 6. Verification

- [x] Licence-free compile on iOS, Android and macOS, against the package sources (core 1.19.1, analytics 6.3.0).
- [x] `tools/l10n/check_catalogues.py` passes with fontTools: 45 catalogues, 0 errors.
- [ ] Unity opens the project, resolves the packages and rewrites `packages-lock.json`. Commit the lock file.
- [ ] After linking: a device build sends `session_start` → `round_end` and the events show in the Event Browser.
- [ ] STATS OFF: no more events, and the deletion request shows in the dashboard.
- [ ] Offline launch: no hang, and the game plays (init fails quietly).

## 7. Risks

- **Core version.** Analytics asks for core ≥ 1.16.0. Unity may resolve that exact version rather than the 1.19.1 the check used. The API this code touches has been stable across 1.x.
- **Unlinked build.** CI builds made before the link log "UGS Analytics unavailable" once and carry on.
- **EU law.** Opt-out for pseudonymous analytics is the owner's decision (S12). If a lawyer asks for opt-in, flip the default (`analyticsOptOut = true` for new profiles) and add a first-success prompt. The code does not change otherwise.
