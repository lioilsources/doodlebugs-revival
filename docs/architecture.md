# Architektura, klíčové soubory a pravidla kódu (přesunuto z CLAUDE.md)

Sekce Architecture, Key Files a Code Rules z CLAUDE.md. Stručný výtah pravidel je v CLAUDE.md.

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

