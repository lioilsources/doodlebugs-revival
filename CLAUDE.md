# CLAUDE.md

Instructions for Claude Code when working in this repository.

## Project

2D multiplayer arcade air combat game. Unity 6000.3.13f1. WWI biplanes. Physics-based movement, one-hit kill, WiFi/couch multiplayer.

## Product Direction (2026-09-11)

The product plan lives in `ROADMAP.md` (Czech). Read it before proposing or
planning any feature; it defines phases, KPIs and open decisions D1–D10.

**Status:** v2.14.0 tagged 2026-11-29 (45 languages); CI ships every `v*.*.*` tag to
TestFlight / Firebase App Distribution. Store submission is plan 33. Boot
shows Home (PLAY / PARTY, `HangarScreen`'s Searching view): PLAY is a solo
session against combat bots on loopback, PARTY is the LAN / Multipeer
pairing flow (`Prompts/36-CLAUDE-PLAN-solo-first.md`). Events go through
`Telemetry.Log` to UGS Analytics (`Meta/UgsTelemetry.cs`, Prompts/37: anonymous,
opt-out STATS ON / OFF in Settings; nothing is sent until the UGS project is
linked). No crash reporting, no Game Center. Local state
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
  `tools/ui_themes/tokens.py` = palettes + WCAG contrast gate (mirror of the
  future `UiThemeCatalog`), `prompts.py` = art prompts (schnell for textless
  art, Qwen-Image only for the wordmark).
- **Plan 32 (`[wip]`, wave 1 implemented):** LEAN, a tilt assist on top of
  POINT/RATE - `Prompts/32-CLAUDE-PLAN-lean-hybrid.md`. Rolling the phone
  into a turn adds up to 15 % turn rate; the meter rewards motion and leaks,
  a held pose earns nothing. `tools/flight/lean_sim.py --check` guards the
  numbers (mirror of the future `Flight/LeanModel.cs`).
- **Plan 38 (`[wip]`, waves 1-1b implemented):** pilot service record - ranks,
  medals, stats over `PlayerProfile` v2 (`Meta/ServiceRecord.cs`,
  `UI/ServiceRecordScreen.cs`); `Prompts/38-CLAUDE-PLAN-service-record.md`.
  Medal keys are append-only (future store achievement ids).

## Tech Stack

- Unity 6000.3.13f1
- Netcode for GameObjects 2.11.0
- Unity Input System 1.19.0
- Platforms: Desktop (Win/macOS), iOS, Android
- Built-in module `com.unity.modules.androidjni` must stay enabled —
  NetworkDiscovery (MulticastLock) and NativeLocalCoop_Android use
  AndroidJavaObject; without it every player build fails with CS1069

## Key Commands

**Run the game:**
1. Open in Unity 6000.3.13f1
2. Scene: `Assets/Doodlebugs/Scenes/Scene01.unity`
3. Play → Start Host

**Multiplayer testing:** Unity menu → ParrelSync → Clone Manager → open clone → Start Client

**Logs (macOS):** `~/Library/Company/Project/Player.log`

**Release:** `git tag v2.1.1 && git push --tags` builds every platform.
Desktop goes through `release.yml` (game-ci, GitHub-hosted); iOS and Android go
through `release-ios.yml` / `release-android.yml` on the self-hosted Mac Mini and
ship to TestFlight and Firebase App Distribution. Both mobile builds run locally too:

```bash
./ci/unity-build.sh android /tmp/out/doodlebugs.apk
./ci/unity-build.sh ios /tmp/out/ios
```

See `ci/README.md` for secrets, runner requirements and the signing details.

## Architecture

**Networking:** Host/Client topology. Client authority for movement, server authority for collisions and damage.

```
Input (Owner) → ShootServerRpc → SpawnBulletClientRpc → all clients instantiate
```

**Ownership pattern:**
```csharp
void Update() {
    if (!IsOwner) return;
    // input only
}
```

**Server authority pattern:**
```csharp
void OnTriggerEnter2D(Collider2D col) {
    if (!IsServer) return;
    // validate collision
}
```

**Spawning/despawning network objects:**
```csharp
NetworkObjectSpawner.SpawnNewNetworkObject(prefab, pos, rot);  // server only
NetworkObjectDespawner.DespawnNetworkObject(networkObject);
```

All network prefabs must be registered in `Assets/Doodlebugs/Prefabs/NetworkPrefabsList.asset`.

## Key Files

| File | Purpose |
|---|---|
| `Scripts/PlayerController.cs` | Movement, collision handling |
| `Scripts/Shooting.cs` | Bullet spawning (ServerRpc → ClientRpc) |
| `Scripts/Bullet.cs` | Projectile, hit detection |
| `Scripts/GameState/GameSetup.cs` | Game flow, singleton access |
| `Scripts/GameState/MatchManager.cs` | Round flow: first to 10 kills / 3 min, results, auto-restart |
| `Scripts/Audio/SfxManager.cs` | One-shot SFX + mobile haptics (clips from `Resources/Sfx`) |
| `Scripts/UI/GameHUD.cs` | HUD: detailed own panel, compact opponents, results overlay |
| `Scripts/Network/ConnectionManager.cs` | Host/client connect flow |
| `Scripts/Input/` | Multi-platform input (desktop/gamepad/gyro/touch) |
| `Scripts/Camera/` | Dynamic screen size, boundaries |
| `Scripts/ForegroundScroller.cs` | Infinite parallax scroll (N sprite copies, loops left) |
| `Scripts/ForegroundTile.cs` | Single destructible tile — disappears on bullet hit |
| `Scripts/ForegroundSpriteGenerator.cs` | Generates placeholder foreground sprite at runtime from alpha |

## Code Rules

- Always `if (!IsOwner) return;` before input handling
- Always `if (!IsServer) return;` before collision/damage logic
- Use `NetworkObjectSpawner` / `NetworkObjectDespawner` — never `Instantiate`/`Destroy` directly on networked objects
- Any networked prefab with a `Rigidbody2D` needs `NetworkRigidbody2D` next to its
  `NetworkTransform` (non-authority instances become kinematic); a `NetworkTransform`
  on a dynamic body is simulated AND overwritten on clients
- No `SendMessage()` — use direct calls or events
- No hardcoded collision strings — prefer tags or layers. The four arena
  edges go through `ArenaBounds` (`Scripts/Camera/ArenaBounds.cs`:
  `ArenaBounds.Left/Right/Ground/Space`, `ArenaBounds.IsSpace(collider)`),
  registered by `ScreenSetup` when it creates the border objects - never
  `GameObject.Find("Left")` or `collider.name == "Space"` again
- Test multiplayer changes with ParrelSync before committing

## Foreground / Parallax Destruction Layer

- Foreground scrolls infinitely left via `ForegroundScroller` using N sprite copies,
  N = ceil(cameraWidth / spriteWidth) + 1, so the wrap/heal always happens off-screen
- Foreground bottom edge is anchored to the bottom of the visible screen via
  `BackgroundProfile.foregroundBottomOffset` (0 = flush with screen bottom)
- Each background has its own foreground sprite; tiles are 1×1 world unit
  (`tilePixelSize` = 50 px of the imported texture — every strip is 4096 px
  wide and every platform caps textures at 2048, so 50 imported px = 100
  source px = 1 unit; the value lives in Scene01, not only in the script).
  A bullet bites 2×2 tiles (`ForegroundTile.OnTriggerEnter2D`), so a plain
  shot takes a 2×2-unit hole; explosion craters are in world units and don't
  care about the tile size. Up to ~450 tiles per copy (Volcano), ~1300 total
- Planes fly **behind** the foreground (render order), bullets collide with it.
  Bullets sit on the `Bullet` layer (8); the 2D collision matrix lets
  `Foreground` collide with `Bullet` only, so planes never touch the tiles
- On bullet hit: `ForegroundTile` flies off as debris (local, non-networked —
  visual only). When the flight ends the tile parks back under its copy
  **disabled** (`ReturnHome`) and the next off-screen wrap re-enables it -
  that is the heal. `ForegroundTileGrid.Generation` tells a landing tile
  whether its copy was rebuilt meanwhile (arena change → the tile is
  destroyed instead). Never `Destroy` a tile at the end of its flight: that
  made every hole permanent and a round ground the terrain down to nothing
- Tiles are **pooled per copy** and the strip layout (opaque cells + tile
  sprites) is cached per strip sprite (`ForegroundScroller.GetLayout`): an
  arena change re-assigns the existing tile objects (`ForegroundTile.Assign`)
  instead of destroying ~1300 and creating ~1300, and the 5 MB `GetPixels32`
  scan runs once per strip per session, not per copy per round. One bite per
  projectile (`Bullet.TryClaimTerrainBite`) - the first tile to see the bullet
  takes the 2x2, neighbours overlapped in the same step stay. Both debris
  paths count toward the 80-tile rubble cap.
- Colliders are `BoxCollider2D` auto-generated per tile from sprite alpha;
  every copy root carries a kinematic `Rigidbody2D` (`useFullKinematicContacts`)
  so the tiles are fixtures of one body. Never let them become static
  colliders again: the scroller moves them every frame and Physics2D would
  rebuild each one per step (~1300 on Volcano) - that was the mobile stutter
- `ForegroundSpriteGenerator` creates a runtime silhouette if no sprite is assigned

**Art asset sizes:**
- Background: 4096×4096 px; `ScreenSetup` stretches it to exactly fill the camera,
  so screen bottom == background bottom
- Foreground: strip 4096 px wide @ PPU 100 = 40.96 world units; height in px = ground
  height (100 px = 1 world unit). Camera always shows 54 world units of width
  (`CameraAspectHandler.minVisibleWidth`), so 3 copies exist at runtime
- Foreground textures **must have Read/Write enabled** (tile splitting reads pixels)
- If `maxTextureSize` downscales the texture, the code compensates via `ppuScale`
  for positions, but `tilePixelSize` counts imported pixels — halve the cap and
  tiles double in world units. Raising the cap to 4096 is not the fix: 11 strips
  with Read/Write would cost ~400 MB more
- Power-up icons: `Resources/Sprites/PowerUps/powerup_{health,shield,repair,damage}.png`,
  96×96 px pixel-art (point filtering), wired into `PowerUp.prefab` via the
  `typeSprites` array on `PowerUp.cs` (enum order) AND loaded by the HUD via
  `Resources.Load`; regenerate with Pillow-based script if the style changes

## Clouds

- Photo clouds in `Resources/Sprites/Clouds` (≤ 512 px, PPU 100), cut from
  `tools/clouds/raw/sky_*.jpg` by `tools/clouds/photo_to_cloud.py`
  (`--apply` writes the sprites, their `.meta` and `Cloud.prefab`). Clouds
  render above planes (order 110) and are cover: bullets stop on the
  `PolygonCollider2D`, which `CloudManager.FitColliderToSprite` refits from
  `Sprite.GetPhysicsShape` on Awake and on every skin change.
- **The collider is baked, not Unity's.** The script writes the outline of
  the solid cloud (alpha ≥ 60 %, eroded 3 px, islands < 2 % dropped, ≤ 48
  points per path) into the `.meta` `physicsShape`; Unity's fallback trace
  left a dozen speck islands per sprite that stopped bullets in visibly
  empty air. Judge the threshold on `tools/clouds/out/collider_overlay.png`,
  never hand-edit the shape in the Sprite Editor (the next `--apply`
  overwrites it).

## Input / Touch Controls

- `IInputProvider` is two axes + a trigger: horizontal = rotation (+1 =
  clockwise = nose down while flying right), vertical = throttle, shoot;
  `GetShootInput(int slot)` is a default interface method (slot 0 =
  `GetShootInput()`), so single-trigger providers never mention slots.
- Desktop: `DesktopInputProvider` / `GamepadInputProvider` (`HybridInputProvider`
  per couch seat via `LocalPlayerManager`). Phone: `LocalPlayerManager` destroys
  itself, so the only path is `InputManager.InputProvider` =
  `TouchInputProvider`, which takes axes from the on-screen stick or - in the
  Gyro scheme - from `MobileInputProvider` (gravity pipeline, `Recenter()`,
  sensor enabled only in that scheme) and one held flag per weapon slot from
  the triggers. Touch-anywhere-to-shoot is gone. A connected gamepad still
  wins on mobile (`InputManager.IsUsingGamepad`), and the controls hide.
- Scheme: `ControlSettings.Scheme` (`Scripts/Meta/`): POINT (`Pointer`,
  stick = direction of flight, `IInputProvider.TryGetHeadingIntent`) is the
  default for new installs, RATE (`Joystick`, the old stick) and Gyro
  opt-in; stored in `PlayerProfile.settings` (the old PlayerPrefs key
  `settings.controlScheme` is imported once when no profile exists; LEAN
  stays in PlayerPrefs). Toggle lives in `UI/SettingsOverlay.cs` (gear
  button in the hangar's top bar) - Phase 2's shake/music/SFX/
  haptics rows go there, not into `GameHUD`.
- `UI/TouchControls.cs` (Prompts/26): runtime-built under a `Screen.safeArea`
  container. Floating stick in the right 50 % × bottom 80 % zone (top strip
  left free for the HANGAR corner button); at rest a dim ghost (alpha 0.35)
  sits at the zone centre (base Ø 260,
  knob Ø 110, travel 90 canvas units, radial dead zone 0.12, expo 1.3 via
  `MobileInputProvider.Curve`; knob clamped to the ring, axes clamped per
  axis so a corner = full throttle + full turn). Stick mapping (2026-09-27,
  playtest): up = turn left, down = turn right, right = throttle up, left =
  throttle down. Stick and triggers also watch their own `Touchscreen`
  touch id and release when it ends, so a lost pointer-up can't wedge them. Triggers bottom-left at
  (150,150) Ø 200 and (150,380) Ø 170; the second appears only when
  `Shooting.SlotCount == 2`. Hold = auto-fire at the cooldown cadence (the
  provider reports pressed every frame, `Shooting.Update` gates). Ring =
  `Image` Radial360 filled with `Shooting.GetCharge01(slot)` - owner-side
  clock, same as the firing gate, no netcode. Hidden whenever
  `GameHUD.IsAnyOverlayOpen`, the plane is in the hangar, or a gamepad is
  active; hiding releases every pointer. Multi-touch = uGUI pointer ids
  (scene EventSystem runs `InputSystemUIInputModule`). The own HUD panel
  moves up to y=260 on mobile to clear the stick zone.
- Weapon slots: `Shooting.NetWeaponId2` (-1 = none) next to `NetWeaponId`;
  `GetWeapon(slot)`, per-slot `_lastFireTime`, `ShootServerRpc(..., slot)`
  resolves the weapon server-side. The hangar draft only fills slot 0 today;
  a second pick (Phase 4) is `ServerSetSelectedWeapon(id, 1)` + a card.
- Trigger icons: `Resources/Sprites/Weapons/weapon_<key>.png`, 96×96
  pixel-art from `tools/weapons/generate_icons.py --apply` (Pillow only,
  no GPU); `WeaponProfile.IconSpriteName` names them and `LoadIcon` falls
  back to `Sprites/Projectiles/metal/<form>` tinted, then to the weapon name.
  Ring/disc/knob sprites are generated at runtime by `UI/UiSprites.cs`.
- RECOVER combo (stall assist): with the engine dead, double-tap the stick
  (desktop: throttle-down key twice, gamepad: left stick click) and
  `PlayerController` flies the flip into the relight window and the pull-out
  to level itself (`IInputProvider.ConsumeRecover`, timeout 4 s).
- iOS `deferSystemGesturesMode` = bottom edge (ProjectSettings) so a thumb on
  the triggers does not summon the home indicator.

## Match Flow / Audio / HUD

- Boot: HangarScreen opens an OPAQUE "Searching" view on the very first frame:
  Home - PLAY, PARTY (CANCEL and the discovery status while a search runs),
  settings gear, version. **Nothing touches the network before a tap**
  (`ConnectionManager.Session` None/Solo/Party), so no Local Network or
  Nearby prompt at launch. PLAY = `ConnectionManager.BeginSolo`: host on
  127.0.0.1 (ports 7790+), `MatchManager.ArmSolo`, battle against
  `MatchManager.SoloBotCount` combat bots without Waiting/PreBattle, tier
  from the profile ladder; HOME (corner in battle, top-bar pill between
  rounds) = `ReturnHome` -> `ServerAbortSession`. PARTY = `BeginParty`, the
  pairing flow below; the hangar morphs into the Waiting hangar on host
  start or the PreBattle/LateJoin hangar from server RPCs.
  The arena is first revealed by battle start or the FLY warm-up button.
  Searching/Waiting overlays are opaque; PreBattle/LateJoin/Intermission
  keep 0.82 alpha (battle/results context behind).
- Game loop (hangar-as-lobby): `MatchManager.GamePhase` is server-authoritative
  — WaitingForPlayers (host opens the Waiting hangar, may FLY out for a
  scoreless warm-up; corner HANGAR button returns) → PreBattleCountdown (2nd
  client connects; `PreBattleSeconds` = 120 s is a safety net only - READY on
  every device is the normal path) → Battle → Intermission/Podium → Battle…
  Matches are NEVER auto-started on connect (`ScoreManager` no longer listens
  to `OnClientConnectedCallback`) — only `MatchManager` calls `RestartMatch()`.
- Warm-up bot (Prompts/25): while the phase is WaitingForPlayers the host
  spawns one AI-flown `PlaneHolder` (`Scripts/Bot/BotManager.cs`, ticked from
  `MatchManager.Update`; `Scripts/Bot/BotBrain.cs` is its `IInputProvider`,
  installed via `PlayerController.SetInputOverride`). It cruises, loops,
  reverses, deliberately stalls and recovers by nosing into the engine-relight
  window, and fires short bursts that mute when a human is in the cone ahead.
  `PlayerController.NetIsBot` + reserved `LocalPlayerIndex` 99 keep it out of
  the HUD panels, roster, READY, score rows, look claims (it wears an
  UNCLAIMED look via `PlaneAppearance.ServerSetLookUnclaimed` and yields the
  shape when a human picks it) and haptics; the kill feed names it "BOT".
  Despawned the frame the phase leaves Waiting; a fresh bot with a fresh
  free (non-premium) look on every appearance. Only the host can be in
  Waiting today, so only the host device sees it.
- Combat bots (Prompts/36): host-owned planes with `LocalPlayerIndex` 90+seat
  (`PlayerController.IsCombatBot`, tier in `NetBotTier`, names "ACE 2" from
  `bot.tier.N`), flown by `BotBrain` + `BotBrain.Combat.cs` (Pursue / Evade /
  Disengage, tiers in `Bot/BotTier.cs`). Unlike the warm-up bot they score,
  have HUD rows and own run state keyed by `MatchManager.ParticipantId`
  (bots: `BotParticipantBase` + seat) - `IsWarmupBot` vs `IsCombatBot`, and
  `IsBot` only where both are meant. The party host adds them with + BOT /
  - BOT (`UI/LanBotControls.cs`, Pilot tier, 4 participants max). Editor:
  `Doodlebugs -> Debug -> Bot Battle / Bot Soak`.
- Late join: a client connecting mid-battle does NOT reset the match. Its
  plane spawns parked (`PlayerController.NetInHangar` — hidden, frozen,
  collider off on every client, no shooting), the client requests a state
  snapshot via `RequestStateSnapshotServerRpc` once its player object is ready
  (phase, full score table, timer, round wins, run state — targeted RPCs), and
  gets a personal LateJoin hangar (`LateJoinSeconds` = 10 s, JOIN deploys
  early). Deploy = `ServerRespawn()` (CloudManager position + 2 s
  invulnerability). If a battle drops below 2 clients the server freezes back
  to WaitingForPlayers (timer frozen, scores kept, run state kept).
- Round = first to `MatchManager.KillTarget` (3) kills or
  `MatchManager.TimeLimitSeconds` (3 min); winner by kills → deaths → collisions.
  Results overlay (`ResultsSeconds`, 4 s) → hangar (`HangarSeconds`, 120 s -
  raised from 30 s once the plane picker held 15 shapes × 50 skins; READY is
  the normal path, the timer is the safety net): weapon draft (keep-current +
  2 random from `WeaponProfile.DraftPool`) + READY check; server restarts
  early when every connected client is ready, otherwise at the auto-start
  timeout (all synced via PlayerController ClientRpcs, same routing pattern
  as ScoreManager).
- Weapons: static registry in `Scripts/Weapons/WeaponProfile.cs` (MG, Twin MG,
  Flak, Heavy Flak, Aero Bomb, Sniper, Rocket, Mine) — every weapon is a
  parametric bullet variant (damage, cooldown, force, gravity, pellets, spread,
  lifetime, explosion radius, acceleration, drag, arm delay, visual scale/tint).
  `Shooting.NetWeaponId` is server-write; hangar picks go through
  `RequestSelectWeaponServerRpc`. The Weapon power-up crate climbs one tier of
  the current weapon's `UpgradesTo` chain and is lost on death/round restart
  (back to the hangar pick). Gadgets, specials, homing, charge, remote
  detonation: see the plans 28-30 summary above.
- Explosive weapons (`ExplosionRadius > 0`): server does an AoE
  `Physics2D.OverlapCircleAll` (damages every plane in range, incl. the
  shooter's own outside the spawn grace), then `ExplodeClientRpc` plays the
  boom and calls `ForegroundScroller.DestroyTilesInRadius` — terrain craters
  are local-visual, synced by position+radius. Bomb = dropped (force 0,
  gravity), Rocket = accelerating thrust, Mine = drag-brakes and lurks (arm
  delay 1.2 s, renders below clouds so it hides in them; unarmed projectiles
  don't carve terrain — `ForegroundTile` checks `Bullet.IsArmed`).
- Run (best-of-5): first client to `MatchManager.RoundWinsTarget` (3) round
  wins takes the run → podium (`PodiumSeconds`, 10 s) → full reset (upgrades,
  weapons, wins). Run points (1 účast / +1 top half / +1 round win, tracked
  per clientId on the server) buy `RunUpgrades` in the hangar: Shield/Hull
  (+1 max segment, cap 5), FireRate (+15 %), Engine (+10 % speed), max 2
  levels each. Bonuses live in synced `PlaneStats.NetMax*`/multiplier
  NetworkVariables and apply to all planes of the buying client.
- SFX are procedurally generated 8-bit WAVs in `Resources/Sfx` played through the
  runtime-created `SfxManager` singleton (no scene wiring); haptics =
  `Handheld.Vibrate()` on own death. Regenerate WAVs with a Pillow-free pure
  Python script if the style changes.
- HUD font: Press Start 2P (OFL, license next to the .ttf) in `Resources/Fonts`.
- HUD panels (bottom-right — the parallax foreground is calmest there): the
  local device's planes get detailed panels (segmented
  shield/health 3+3, speed 12 segments, power-up chips with DMG countdown +
  handling %); remote opponents get compact rows (name + K|D|C + 3+3 pips)
  to save space on mobile.
- Kill feed (top-left, max 4 fading lines): all death paths send
  `PlayerController.SyncKillFeedClientRpc` with a `KillCause`; lines like
  "A > B" (shot), "A >< B" (midair), "B CRASHED" / "B LOST".
- Damage smoke: `PlaneVisualEffects` drives a runtime-created ParticleSystem
  from synced `NetHealth` (2 HP light grey, 1 HP heavy dark). On death a local
  `WreckEffect` (visual only, non-networked) tumbles down with smoke and
  explodes on the ground. Shared particle texture/material in `EffectAssets`.
- Mobile gyro: gravity is low-pass filtered, dead-zone remap is continuous,
  response has an expo curve, and the neutral hold angle auto-calibrates
  ~0.5 s after start (`MobileInputProvider.Recenter()` re-captures it).

## Plane Skins & Shapes

- A plane's look = (shape, skin): `PlaneModelCatalog` (16 concepts, 15
  shipped — canard never passed the gate; all free) × `PlaneSkinCatalog`
  (50 liveries: 12 free + 4 IAP bundles via `IAPManager`, store products not
  created yet so premium skins are effectively unbuyable — the paywall is
  deliberately inert until then). Both are server-write NetworkVariables on `PlaneAppearance`
  (`NetModelId` / `NetSkinId`); hangar picks go through
  `RequestSelectModelServerRpc` / `RequestSelectSkinServerRpc`.
  `PlaneSkinManager` (scene NetworkObject — `Doodlebugs → Setup Plane Skin
  Manager` once, commit Scene01) arbitrates uniqueness **per shape** - no two
  players fly the same silhouette, whatever it is painted (2026-09-06,
  superseding plan 23 D1a's per-combo rule). Skins may repeat freely: two
  identical liveries on different shapes still read apart mid-dogfight, two
  identical shapes in different colours do not. Picker = PLANE button in every
  hangar (`GameHUD`): shape row above the skin grid, every card previews the
  combo with the other current half; only shape cards can show TAKEN.
- **The hitbox is not the sprite**: one shared 50×50 px `BoxCollider2D` on
  `PlaneHolder` for every shape. Every model must pass the envelope gate
  (`tools/planes/gate.py`, mirrored in `Doodlebugs → Validate Plane
  Models`) — never add per-model colliders or read sprite bounds in gameplay.
- Assets: `Resources/Sprites/PlaneSkins/skin_<key>.png` (baked skins on the
  original BiPlane1) + `PlaneSkins/Swatches/swatch_<key>.png` (128×128
  patterns); `Resources/Sprites/PlaneModels/model_<key>.png` (red base =
  starter livery) + `model_<key>_mask.png` (R paint, G tail accent, A alpha).
  Skins are composited onto non-base shapes **at runtime**
  (`PlaneModelCatalog.LoadSprite`, textures must stay Read/Write) with the
  same luminance multiply the offline skin bake uses; the tail accent stays
  pure red so `ColorReplace` still tints it per player.
- Pipelines (SPARK ComfyUI, `tools/backgrounds/spark_backgrounds.py` client):
  `tools/skins/generate_skins.py` (render / swatches / apply) and
  `tools/planes/generate_planes.py` (render → post → sheet → apply; FLUX
  Kontext with BiPlane1 as reference, RMBG + white-key, normalise, quantise,
  mask split, gate). Keys/ids in `skins.py` / `planes.py` must match the C#
  catalogs; `apply` writes the `.meta` files (`tools/planes/unity_meta.py`).

## Projectile Elements

- A plane's **shape** decides what its projectiles are made of
  (`PlaneModelDef.Element`, plan 24 decision D1): dragon = Fire, unicorn =
  Lightning, wasp/fly = Venom, spacecraft + Rocket = Plasma,
  goose/ornithopter/paper plane/delta glider = Air, everything else = Metal.
  Skins stay pure liveries. Registry: `Scripts/Weapons/ProjectileElement.cs`
  (ids go over the network - stable once shipped, like `WeaponType`).
- **Presentation only** (D5). No element changes damage, cooldown or range;
  the weapon draft stays the only place balance lives. Elements change the
  projectile sprite, its trail, the impact/explosion visuals and the sounds.
- `Bullet` syncs a server-write `_elementId` next to `_weaponId`;
  `Shooting.SpawnBullet` resolves it from the shooter's
  `PlaneAppearance.NetModelId`. Both impact and explosion ClientRpcs carry
  the element, so a late joiner and every spectator see the same splash.
- **Everything degrades to the old look.** Sprite lookup order is
  `Sprites/Projectiles/<element>/<form>` → the same under `metal` →
  `WeaponProfile.ProjectileSpriteName` → the shared tracer tinted with the
  element colour. Flipbooks fall back `Effects/<element>/<kind>` →
  `Effects/metal/<kind>` → the legacy `explosion.prefab`. Sounds fall back to
  the generic procedural clips. A build with no generated art still runs.
- **Hitbox = the opaque pixels of the drawn sprite** (`Bullet.FitHitbox`,
  alpha > 64, cached per sprite, floor 0.25 world units per axis). The
  prefab's `BoxCollider2D` is sized for the legacy 1289 px tracer at the
  prefab's tiny scale; `ApplyArtScale` scales the object ~3.5x for the 32 px
  art and a box riding along with it was 19 x 7.5 units (v2.8–v2.9.1: one
  shot bit a quarter of the terrain, bullets stopped in empty air ten units
  short of a cloud, planes were hit from across the screen). Projectile
  textures must stay Read/Write for the pixel scan. Bullet body uses
  Continuous collision - at sniper speed a shot moves ~1 unit per step.
- Eight weapons draw as **six forms** (`ElementProfile.SpriteForm`): tracer
  (MG, Twin MG), pellet (Flak, Heavy Flak), bomb, bolt (Sniper), rocket,
  mine. Sounds collapse further into two groups, `gun` and `heavy` (D6) -
  under the shot pitch jitter per-weapon clips are inaudible.
- Trails and bursts are **runtime ParticleSystems**, not assets:
  `EffectAssets.CreateTrailSystem` / `CreateBurst` with per-element presets
  and five generated 32x32 particle shapes (soft circle, spark, droplet,
  square, feather). The trail is **detached on despawn** (`Bullet.ReleaseTrail`)
  or its last puffs would vanish with the bullet.
- Flipbooks are numbered PNGs (`<kind>_00.png`...) played by
  `FlipbookEffect` via `EffectLibrary` - no Animator controller per element.
  Impact = 6 frames 64x64, explosion = 8 frames 96x96 scaled by blast radius.
- **Art assets:** `Resources/Sprites/Projectiles/<element>/<form>.png`
  (point filter, PPU 100), `Resources/Sprites/Effects/<element>/<kind>_NN.png`,
  `Resources/Sfx/Elements/<element>/sfx_{shoot_gun,shoot_heavy,impact,explosion}.wav`
  (mono 44.1 kHz 16-bit, matching the procedural set).
- **Pipeline:** `tools/weapons/` - `generate_projectiles.py` (FLUX on SPARK),
  `generate_effects.py` (FLUX contact sheet, or `--procedural` Pillow
  flipbooks that need no GPU), `generate_sfx.py` (ElevenLabs sound-generation
  API, key in `ELEVENLABS_API_KEY`). Same render/post/sheet/apply shape as
  `tools/planes/`. Keys and ids in `elements.py` / `forms.py` must match
  `ProjectileElement.cs`. Design notes:
  `Prompts/24-CLAUDE-PLAN-projectile-elements.md`.

## Backgrounds / Parallax Profiles

- A map = `BackgroundProfile` ScriptableObject (`Prefabs/Backgrounds/Profile_*.asset`):
  background sprite + optional foreground sprite + scroll speed (-2) / bottom
  offset (0) / scale (1). Registered in the `profiles` array on the
  `BackgroundManager` object in Scene01; selection is a server-write
  `NetworkVariable<int>` so clients and late joiners always match.
- The arena ROTATES every round: `MatchManager` calls
  `BackgroundManager.SelectRandomBackground()` at battle start and at the top
  of every intermission (terrain rebuild pops behind the hangar overlay).
  `SelectRandomBackground` never repeats the current index.
- Warm-up (Waiting lobby): the arena changes **only on FLY out of the
  hangar** (`BackgroundManager.ServerOnWarmUpFlyOut`, called by
  `GameHUD.HideHangarForWarmup` on the host; the first FLY keeps the arena
  drawn at host start, every later one walks the playlist). There is no
  timer any more - the synchronous terrain rebuild (~1300 tiles) is a
  visible hitch, so it must land on the hangar transition, never mid-flight.
- **Asset sizes:** background 4096×2732 px landscape PNG (Sprite, PPU 100,
  pivot Center, Read/Write OFF — it is only stretched by `ScreenSetup`).
  Foreground strip: 4096 px wide, height = terrain height in px
  (100 px = 1 world unit, existing strips ~1250-1300 px), transparent
  silhouette PNG (Sprite, PPU 100, pivot **Bottom-Left**, **Read/Write ON** —
  tile splitting reads pixels). No foreground = runtime placeholder.
- **Pipeline for new maps:** drop `Sprites/Background/<Name>.png` and
  optionally `Sprites/Foreground/<Name>_fg.png`, then run
  **Doodlebugs → Sync Background Profiles** (menu,
  `Editor/BackgroundProfileSync.cs`) — it fixes import settings, creates
  `Profile_<Name>.asset` and re-registers all profiles on the scene's
  BackgroundManager. Textures already claimed by a profile are skipped, so
  the sync is idempotent. In batchmode/CI use
  `-executeMethod BackgroundProfileSync.SyncBatch` — it opens Scene01 first
  (the menu item works on whatever scene is open, which in batchmode is an
  empty untitled one). Profiles can also be authored by hand:
  Create → Doodlebugs → Background Profile, then add to the scene array.
- **Current maps (2026-09-04):** Metropolis, MistyPeaks, DuneSea, Volcano,
  Orbit — generated by `tools/backgrounds/` (FLUX on SPARK, `--seam blend`).
  The seven photo-era maps (Manhattan, Teheran, SierraNevada, Sky, Rainbow,
  Sunny_beach, Smart_wings) and their sprites were deleted with this batch;
  they are in git history if one is ever wanted back.

## LAN Discovery / Platform Notes

- Flow: every instance listens for UDP broadcasts on port 47777 (5 s desktop / 10 s
  mobile, + per-instance 0–2 s jitter) → on timeout it becomes host, broadcasts once
  per second, game runs on UDP 7777. First device to give up searching hosts;
  everyone else joins.
- Split-brain guard: a host with an empty lobby keeps listening (host-watch mode);
  when it hears a competing host's broadcast, the one with the larger `instanceId`
  shuts down and joins the other (deterministic tie-break, mirrors the NativeP2P
  path).
- Broadcast goes to the subnet-directed address computed from the interface netmask
  (works on non-/24 nets like iPhone hotspot) plus 255.255.255.255 as fallback.
- Own broadcasts are filtered by a per-process `instanceId` (not by IP), so
  ParrelSync clones on one machine can discover each other.
- **iOS:** `iOSLocalNetworkPostProcess` auto-adds `NSLocalNetworkUsageDescription`
  at build time. UDP broadcast on iOS 14+ additionally needs the Apple-granted
  `com.apple.developer.networking.multicast` entitlement — flip
  `AddMulticastEntitlement` in that file to true once Apple grants it
  (request: https://developer.apple.com/contact/request/networking-multicast).
  Without it, iOS devices may not pair over broadcast even after the user accepts
  the local-network prompt.
- **Android:** `NetworkDiscovery` acquires a `WifiManager.MulticastLock` while
  listening (many devices drop inbound broadcasts without it) and releases it after.

## Known Issues

- Cloud collision: until 2026-10-23 bullets stopped ~10 units short of a
  cloud because of the oversized bullet hitbox (see Projectile Elements).
  Clouds are now Kinematic bodies moved with `MovePosition` on the server
  (`Cloud.prefab` + `Cloud.FixedUpdate`; teleports also set `rb.position`).
  If a visual de-sync is still reproduced, what is left is NetworkTransform
  interpolation on clients: the impact spark (`PlayHitFxClientRpc`) is drawn
  at the server's position, the bullet sprite vanishes at the interpolated one.
  Bullets got `NetworkRigidbody2D` in v2.8.2 (clients used to simulate them
  locally while the NetworkTransform overwrote them) - re-check the bullet half
