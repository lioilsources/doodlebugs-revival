# App Store — Doodlebugs Revival 2.12

Podklady pro App Store Connect (plán `Prompts/33`). Texty jsou anglicky:
první verze vychází jen v angličtině (ROADMAP §3, jeden jazyk na lokalitu).
Google Play: `marketing/playstore.md`.

## Name (30)
Doodlebugs Revival

## Subtitle (30)
Couch WWI biplane dogfights

## Promotional text (170)
Grab a friend, sit in the same room and dogfight. Pick a plane, draft a
weapon, first to three kills wins. No accounts, no ads, no pay-to-win.

## Description
Grab a friend, sit in the same room, and dogfight.

Doodlebugs Revival is a local-multiplayer biplane arcade shooter. Nearby
iPhones and iPads find each other on their own, over Wi-Fi or Bluetooth:
no accounts, no servers, no setup. Launch the game on both, they pair in
seconds, and the sky fills with tracer fire. Alone? Tap PRACTICE and fly
against a training drone.

- FAST ROUNDS: first to 3 kills or the 3-minute bell. Best-of-5 runs with
  a podium for the champion.
- THE HANGAR: before every round, draft a weapon (machine guns, flak,
  bombs, rockets, mines, homing seekers), pick a gadget (nitro, barrel
  roll, thunderclap) and spend run points on shield, hull, engine and
  fire-rate upgrades.
- 15 PLANES, 12 PAINTS: from the classic biplane to a dragon, a wasp and a
  paper plane. Every shape fires its own element - fire, lightning, venom,
  plasma.
- DESTRUCTIBLE GROUND: five arenas from a city skyline to a volcano. Shoot
  the terrain apart tile by tile and hide in the clouds.
- SUPPLY DROPS: shoot a crate out of the sky for a special weapon.
- STALL AND RECOVER: let the engine die, flip, relight it - or double-tap
  the stick and the plane does it for you.
- PICK A LOOK: ten hangar themes, from poster art to arcade neon.

No ads, no pay-to-win, no account. Just planes.

Playing together needs a second iPhone or iPad nearby. iPhones and
Android phones do not play with each other.

## Keywords (100)
biplane,dogfight,local multiplayer,couch,arcade,plane,shooter,retro,pixel,party,versus,bluetooth

## URLs
- Support URL: https://github.com/lioilsources/doodlebugs-revival
- Marketing URL: https://olin.now/doodlebugs
- Privacy Policy URL: https://lioilsources.github.io/doodlebugs-revival/privacy.html

## Privacy labels
Since v2.15 (UGS Analytics, Prompts/37) - Data Not Linked to You,
no tracking:
- Usage Data > Product Interaction - Analytics
- Diagnostics > Crash Data, Performance Data, Other Diagnostic Data -
  Analytics (Cloud Diagnostics crash reports since plan 37 step 4)
- Identifiers > Device ID - Analytics (the UGS installation id)
- Location > Coarse Location - Analytics (country from the IP)
- Purchases > Purchase History - Analytics (`iap_purchase` / `iap_fail`
  events: product id and result, no payment data)
"Used to track you": No. No ads SDK, no accounts, no IDFA, no ATT prompt.
Peer names in MultipeerConnectivity never leave the devices.

## Age rating
Cartoon or Fantasy Violence: Infrequent/Mild. Multiplayer without
free-form communication (no chat). No web access, no ads, not Made for
Kids. Expect 9+.

## Price and availability
Free, all territories. EU trader status: fill in under Business before
submitting (required for the EU storefronts).

## Release
Manual release after approval (plan 33 R7).

## App Review notes (paste as is)

```
Local multiplayer dogfight for 2-8 nearby devices. No accounts, no
servers, no ads; in-app purchases are cosmetic liveries only.

ONE DEVICE: launch, tap PRACTICE, then FLY. You fly a practice round
against a training drone (right thumb: the stick steers, left thumb: the
round buttons fire).

TWO DEVICES: launch on both and accept the Local Network prompt. They pair
automatically in about 10 seconds. Tap READY on both. First to 3 kills
wins the round, best of 5.

Local Network and Bluetooth are used only to find nearby players.
```

## Screenshots (landscape)
- iPhone 6.9": 2868×1320 (required set).
- iPad 13": 2732×2048, only if the iPad passes the device check (plan 33
  R5); otherwise the build is iPhone-only.
- Five shots: boot screen with PRACTICE, hangar on the WEAPON tab, PLANE
  tab, dogfight with an explosion, podium.
- What to capture and how to resize: `Prompts/34-SCREENSHOTS_HANDOFF.md`.

## App preview video (optional)
Two devices pairing and one round, under 30 s for the store, under 2 min
for the review notes.
