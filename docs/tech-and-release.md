# Tech stack, příkazy a release (přesunuto z CLAUDE.md)

Sekce Tech Stack a Key Commands z CLAUDE.md.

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

