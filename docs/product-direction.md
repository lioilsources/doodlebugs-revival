# Product direction a plány 28–38 (přesunuto z CLAUDE.md)

Původní sekce „Product Direction“ z CLAUDE.md, beze ztráty (anglicky). Produktový plán a stavy fází: `ROADMAP.md`.

## Product Direction (2026-09-11)

The product plan lives in `ROADMAP.md` (Czech). Read it before proposing or
planning any feature; it defines phases, KPIs and open decisions D1–D10.

**Status:** v2.14.0 tagged 2026-11-29 (45 languages); CI ships every `v*.*.*` tag to
TestFlight / Firebase App Distribution. Store submission is plan 33. Boot
shows Home (PLAY / PARTY, `HangarScreen`'s Searching view): PLAY is a solo
session against combat bots on loopback, PARTY is the LAN / Multipeer
pairing flow (`Prompts/36-CLAUDE-PLAN-solo-first.md`). Events go through
`Telemetry.Log` to UGS Analytics (`Meta/UgsTelemetry.cs`, Prompts/37: anonymous,
opt-out STATS ON / OFF in Settings; the UGS project is linked, Cloud
Diagnostics crash reporting is on since 2026-12-09). No Game Center. Local state
lives in `PlayerProfile` (`Scripts/Meta/PlayerProfile.cs`, `profile.json`
in persistentDataPath; `ProfileRecorder` adds the local rows at every round
end). UI strings go through `Loc` (`Scripts/Localization/Loc.cs`, 45
catalogues in `Resources/Localization`; `tools/l10n/check_catalogues.py`
must pass): a new string is a key in `en.txt` plus all 44 other
catalogues - no hardcoded UI text. Theme fonts are Latin-only subsets: a
catalogue lists the ones lacking its glyphs in `@nofont=`, and `Loc.Cover`
(called from `UiTheme` font loading) swaps them for the OS font;
regenerate with `check_catalogues.py --fix-font` (needs fontTools). Text a
server sends for clients to show (pickup lines) travels as a token and is
resolved per client (`PowerUp.PickupText`).

**North star:** open the app anywhere, alone, offline → shooting within
15 s → a reason to play one more round and to come back tomorrow. LAN party
stays the differentiator, never the precondition.

**Phases** (each shippable on its own; details, acceptance criteria and
effort in ROADMAP.md §4):

| Phase | Version | Delivers |
|---|---|---|
| 0 Foundation | v2.9 | UGS Analytics + Cloud Diagnostics, `PlayerProfile` JSON save, `Tween` util, perf budget |
| 1 Solo-first | v3.0 | Combat bots (Rookie/Pilot/Ace/Baron) from `BotBrain`, PLAY button at boot, bots in LAN, **App Store submission** |
| 2 Juice | v3.1 | Tweened UI, camera shake, callouts, results sequence with stars, haptic taxonomy, audio layers |
| 3 Campaign | v3.2 | `LevelDef` SOs, 5 worlds × 10 levels, saga map screen, FTUE levels 1–3, retry flow |
| 4 Meta | v3.3 | Scrap currency, unlocks, collection screen, real IAP products, starter pack, loadout boosters |
| 5 Daily | v3.4 | Daily rewards, missions, local notifications, live-ops cadence, cloud save |
| 6 Social/Store | v3.5 | Game Center, review prompt, share card, cs+en localisation, screenshots/video |
| 7 Online | v4.0 | Relay/Lobby - only if data after v3.4 says LAN + bots is not enough |

**Rules for every new plan and PR** (ROADMAP.md §3):

- **Solo-first.** Every screen and mode must make sense with one device and
  no connection. LAN is a bonus that appears, never a gate.
- **15-second rule.** Cold start → first shot under 15 s. No account, no
  setup; network/notification permission prompts only after a first success.
- **Four channels per event.** Kill, death, hit, pickup, round end, run end,
  purchase: visual + audio + haptic + UI number/text. Missing one = not done.
- **No pay-to-win, no lives/energy, no login wall, no interstitial ads.**
  Money buys cosmetics and time only; in a LAN party everything
  gameplay-relevant is available to everyone.
- **One language per locale.** Fully localised or fully English - a mixed
  UI is an App Review rejection (Lexify 2.2.2, 2026-09-03).
- **Measurable.** A feature ships with its analytics event(s) or it is not
  shipped.
- **Never touch `Time.timeScale` in LAN.** Hit-stop/slow-mo only when the
  host is the only simulation (solo).
- **`GameHUD` stops growing.** New screens (map, shop, collection, daily)
  go in their own `Scripts/UI/*` classes over a shared tween/layout util.

**Plan-doc convention:** every phase or feature gets
`Prompts/NN-CLAUDE-PLAN-<topic>.md` (status line, decisions table with the
owner, files, exact seams, verification steps, risks - see Prompts/25) before
code; ROADMAP.md status markers move `[ ]` → `[plan]` → `[wip]` → `[done vX.Y]`.
`CHANGELOG.md` stopped at 31/03/2026 and does not track tags - GitHub
Releases are the release record until it is revived or formally retired.

**Plans 28-30 (2026-11-18, `[wip]`, implemented, device test pending):**
`Prompts/28` flight feel, `Prompts/29` arsenal (waves 1+2; wave 3 open),
`Prompts/30` hangar UX (`Prompts/30-hangar-mockup.html` = size spec). Read
the relevant one before touching flight, weapons or hangar UI. Summary:
- **Flight** = `Scripts/Flight/FlightTuning.cs` (presets CLASSIC+/ARCADE/ACE,
  ARCADE compiled) + `FlightModel.cs` (turn envelope peaking at corner
  speed, attack/release, snap, turn bleed). Pilot maturity is dead code.
  Damage costs handling only on the hull, floor 85 %. Flight Lab = 5 taps
  on the SETTINGS title; flight overrides apply in the lobby only.
  `Effects/PlaneFlightVisuals.cs` = bank, half-roll (flipY), wingtip
  trails, stall shudder, Lance beam, bomb aim dots. Never rotate the
  `Plane` child: its rotation is the relight-window test.
- **Arsenal**: slot 1 = gadget (`Weapons/GadgetProfile.cs`: NITRO default,
  BARREL ROLL, THUNDERCLAP), slot 0 = drafted weapon or a supply-drop
  special with ammo. Every draftable weapon has a Mk II (crate never
  empty). Knockback via `PlayerController.ServerApplyImpulse` (owner
  applies it); knocked into the ground = `KillCause.Slammed` kill.
  `WeaponType` ids are append-only, array index == enum value
  (`WeaponProfile.Validate` logs a mismatch). Supply drop =
  `PowerUpManager` timer in Battle, a shootable `PowerUp`.
- **UI**: menus live on `UI/Kit/MenuCanvas` (800x400 Expand, ~0.94 pt per
  unit on an iPhone mini), built from `UI/Kit/Ui.cs` + `UiTheme` (Barlow
  fonts, min text 12, min touch 48; `UiAudit` warns in dev builds).
  `UI/HangarScreen.cs` owns every hangar mode + plane/arena pickers;
  `GameHUD` keeps HUD, kill feed, results, podium only.
- **Plan 31 (`[wip]`, implemented, device test pending):** ten UI themes over
  the same hangar layout - `Prompts/31-CLAUDE-PLAN-ui-themes.md`, mockup next
  to it. `UiTheme` is a facade over `UI/Kit/UiThemeCatalog` (`Ink` = text on
  paper, `Line` = outlines, `OnBackdrop` = text on the arena); screens rebuild
  on `UiTheme.Changed`. Art in `Resources/Sprites/UiThemes/<key>/`, fonts via
  `tools/ui_themes/fetch_fonts.py`.
  `tools/ui_themes/tokens.py` = palettes + WCAG contrast gate (mirror of
  `UiThemeCatalog`), `prompts.py` = art prompts (schnell for textless
  art, Qwen-Image only for the wordmark).
- **Plan 32 (`[wip]`, wave 1 implemented):** LEAN, a tilt assist on top of
  POINT/RATE - `Prompts/32-CLAUDE-PLAN-lean-hybrid.md`. Rolling the phone
  into a turn adds up to 15 % turn rate; the meter rewards motion and leaks,
  a held pose earns nothing. `tools/flight/lean_sim.py --check` guards the
  numbers (mirror of `Flight/LeanModel.cs`).
- **Plan 38 (`[wip]`, waves 1-1b implemented):** pilot service record - ranks,
  medals, stats over `PlayerProfile` v2 (`Meta/ServiceRecord.cs`,
  `UI/ServiceRecordScreen.cs`); `Prompts/38-CLAUDE-PLAN-service-record.md`.
  Medal keys are append-only (future store achievement ids).

