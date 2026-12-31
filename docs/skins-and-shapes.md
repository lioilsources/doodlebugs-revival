# Skiny a tvary letadel (přesunuto z CLAUDE.md)

Sekce Plane Skins & Shapes z CLAUDE.md.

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

