# doodlebugs-revival

## Účel
2D multiplayer arkádová letecká hra (dvouplošníky WWI), Unity 6000.3.13f1, NGO 2.11.0.
Solo proti botům (PLAY) i LAN/Multipeer party (PARTY). Desktop, iOS, Android.
Produktový směr, fáze a rozhodnutí D1–D10: `ROADMAP.md` (česky) — čti před plánováním funkce.

## Build a test
```
# Unity: otevři projekt, scéna Assets/Doodlebugs/Scenes/Scene01.unity, Play
./ci/unity-build.sh android <out>.apk      # lokální mobilní build
./ci/unity-build.sh ios <out-dir>
python3 tools/l10n/check_catalogues.py     # musí projít (--fix-font opraví @nofont)
python3 tools/flight/lean_sim.py --check   # čísla LEAN
python3 tools/planes/gate.py               # obálka modelů letadel
```
Release: `git tag vX.Y.Z && git push --tags`. Desktop `release.yml` (game-ci), iOS/Android
`release-ios.yml` / `release-android.yml` na self-hosted Macu → TestFlight + Firebase.
Podpisy a secrets: `ci/README.md`. Multiplayer test: ParrelSync clone.
Stav: v2.14.0 (45 jazyků); telemetrie UGS zapojena, Cloud Diagnostics zapnuté.

## Mapa (`Assets/Doodlebugs/Scripts/`)
- `Flight/` letový model a ladění · `Weapons/` zbraně, gadgety, elementy · `Bot/` boti
- `GameState/` MatchManager (fáze zápasu) · `Network/` ConnectionManager, discovery
- `Meta/` PlayerProfile, Telemetry/UgsTelemetry, ServiceRecord, StoreReview
- `UI/` HangarScreen, GameHUD (jen HUD/results), `UI/Kit/` Ui + UiTheme + UiTween
- `Localization/Loc.cs` + `Resources/Localization/*.txt` (45 katalogů)
- `tools/` generační pipeline (FLUX/ComfyUI na SPARKu) pro letadla, skiny, arény, ikony
- `ci/`, `fastlane/`, `marketing/` (store texty), `Prompts/NN-CLAUDE-PLAN-*.md` (plány)

## Invarianty
- Pravidla každého plánu a PR (ROADMAP §3): solo-first (LAN jen bonus), start → první
  výstřel < 15 s bez účtu, čtyři kanály na událost (vizuál+zvuk+haptika+text), bez
  pay-to-win/energie/login wallu/interstitial reklam, jeden jazyk na locale, feature
  s eventem, `GameHUD` neroste (nové obrazovky do `Scripts/UI/*`).
- Nikdy `Time.timeScale` v LAN (hit-stop jen solo).
- Žádný nový UI text natvrdo: klíč v `en.txt` + všech 44 dalších katalozích přes `Loc`.
- Síť: host/client; `if (!IsOwner) return;` před vstupem, `if (!IsServer) return;`
  před kolizí/poškozením; spawn/despawn jen přes `NetworkObjectSpawner/Despawner`;
  networked prefab musí být v `Prefabs/NetworkPrefabsList.asset`; `Rigidbody2D`
  s `NetworkTransform` potřebuje `NetworkRigidbody2D`.
- Žádný `SendMessage()`; hrany arény přes `ArenaBounds`, ne `Find("Left")`.
- Hitbox letadla je jeden `BoxCollider2D` 50×50 pro všechny tvary; nový model musí
  projít `tools/planes/gate.py`. Nerotuj dítě `Plane` (test relight okna).
- `WeaponType` a ID elementů/medailí jsou append-only (jdou po síti / do store).
- Textury popředí, skinů a projektilů musí mít Read/Write; tile popředí se nikdy
  neničí (`Destroy`), jen parkují (`ReturnHome`) — jinak jsou díry trvalé.
- Modul `com.unity.modules.androidjni` musí zůstat zapnutý (jinak CS1069 na playeru).
- Nic nespouští síť před klepnutím (`ConnectionManager.Session` None/Solo/Party).
- Plán nové fáze/funkce: `Prompts/NN-CLAUDE-PLAN-<téma>.md` před kódem; stavy v
  ROADMAP `[ ]` → `[plan]` → `[wip]` → `[done vX.Y]`. CHANGELOG.md je zastaralý (od 31. 3. 2026);
  záznam vydání = GitHub Releases.

## Kam dál (`docs/`, přesunuto z původního CLAUDE.md beze ztráty)
- `docs/product-direction.md` — fáze, stav, plány 28–38 (let, arzenál, hangár, motivy, LEAN, služební záznam)
- `docs/tech-and-release.md` · `docs/architecture.md` (síťové vzory, klíčové soubory, pravidla kódu)
- `docs/match-flow.md` — fáze zápasu, boti, late join, zbraně, run, HUD, kill feed
- `docs/input-touch.md` — vstup, dotykové ovládání, schémata
- `docs/foreground-and-clouds.md` · `docs/backgrounds.md` · `docs/skins-and-shapes.md` · `docs/projectile-elements.md`
- `docs/lan-and-platform.md` — discovery, iOS multicast entitlement, Android MulticastLock
- `docs/known-issues.md`
