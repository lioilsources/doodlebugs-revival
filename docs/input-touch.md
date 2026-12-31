# Vstup a dotykové ovládání (přesunuto z CLAUDE.md)

Sekce Input / Touch Controls z CLAUDE.md.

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

