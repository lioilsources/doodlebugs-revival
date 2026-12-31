# Známé problémy (přesunuto z CLAUDE.md)

Sekce Known Issues z CLAUDE.md (původní text končil touto větou).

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
