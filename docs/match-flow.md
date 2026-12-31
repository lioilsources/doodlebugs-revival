# Průběh zápasu, audio, HUD, boti (přesunuto z CLAUDE.md)

Sekce Match Flow / Audio / HUD z CLAUDE.md.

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

