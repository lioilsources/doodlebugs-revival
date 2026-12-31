# Popředí (destruktivní parallax) a mraky (přesunuto z CLAUDE.md)

Sekce Foreground / Parallax Destruction Layer a Clouds z CLAUDE.md.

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

