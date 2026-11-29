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

## 2. Owner: linking the UGS project (one-time, about 15 min)

1. Go to **cloud.unity.com** and sign in with the Unity ID that owns the licence.
   - Pick the organisation, or create one.
   - Under **Projects → Create project**, name it "Doodlebugs Revival".
2. Open the project in Unity 6000.3.13f1. The Hub licence must work; on the dev Mac it was broken on 2026-11-13, so use the Mac Mini if needed.
   - Go to **Edit → Project Settings → Services**.
   - Pick the organisation, then **Use an existing Unity project ID** → "Doodlebugs Revival" → **Link**.
   - Unity writes `cloudProjectId`, `projectName` and `organizationId` into `ProjectSettings/ProjectSettings.asset`.
   - **Commit that change.** CI builds read it from git, and without it the build sends nothing.
3. In the dashboard, under **Analytics → Overview**, finish the first-run wizard.
   - The "Analytics SDK: 5.0 or later" option is correct for 6.x.
   - Nothing about consent needs configuring: the SDK only collects after `StartDataCollection`, which the game calls.
4. Optional, recommended: in **Project Settings → Services → Diagnostics**, switch on crash and exception reporting. This is T4, and it needs the link from step 2.
5. In **Analytics → Event Manager**, create the custom events below with their parameters.
   - Events and parameters not defined there arrive as *invalid* and do not show in reports.
   - In UGS a parameter is shared across events and has one type. Create each parameter once, then attach it to every event that uses it.
6. Check that it works with a TestFlight or Firebase build:
   - play one round;
   - within about 15 min the events appear under **Analytics → Event Browser**.

The UGS project ID is not a secret. Its free tier covers this game easily.

## 3. Owner: store paperwork (blocks submission, not TestFlight)

- **App Store Connect → App Privacy:** the old answer was "Data Not Collected". Replace it with the list in `marketing/appstore.md` §Privacy labels.
- **Play Console → Data safety:** use the list in `marketing/playstore.md`.
- **Privacy policy:** `docs/privacy.html` is updated in this PR and goes live on GitHub Pages when the PR merges. Review the wording; the legal call is yours (S12).
- **Store descriptions:** "no data collection" is now false.
  - The en-* files say "no account" instead.
  - The other 41 languages still carry the translated claim and must be fixed in WP8 before submission.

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
| `plane_pick`, `skin_pick` | id i |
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

UGS adds its own standard events (`gameStarted`, `gameEnded`, `newPlayer`, `clientDevice`) and fields (platform, version, country).

Renames made to keep one type per parameter:
- `arena_toggle.arena` → `arena_index` (`arena` is the string key elsewhere);
- `solo_tier_change.from/to` → `from_tier/to_tier`;
- `pickup.type` → `pickup_type`;
- `hangar_open.mode` → `hangar_mode` (a different meaning from solo/party);
- `flight_preset.name` → `preset`.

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
