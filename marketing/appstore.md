# App Store — Doodlebugs Revival 3.0

Podklady pro App Store Connect (plán `Prompts/33`, WP8 plánu 36). Hra i
obchod jsou ve 45 jazycích (ROADMAP §3, jeden jazyk na lokalitu).
Google Play: `marketing/playstore.md`.

## Texts
Name, subtitle, promotional text, description and keywords live in
`fastlane/metadata/ios/<locale>/` - en-US is the source, 45 locales in
all (the app UI is fully localised since v2.14). URLs for every locale:
`fastlane/metadata/ios/default/`. Upload without a binary or a submit:
lane `ios_store_media` (`STORE_VERSION=3.0.0`). Limits and keyword commas:
`tools/l10n/check_catalogues.py`.

## URLs
- Support URL: https://github.com/lioilsources/doodlebugs-revival
- Marketing URL: https://olin.now/doodlebugs
- Privacy Policy URL: https://lioilsources.github.io/doodlebugs-revival/privacy.html

## Privacy labels
Data Not Collected. No analytics, no ads SDK, no accounts. Peer names in
MultipeerConnectivity never leave the devices.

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
Arcade biplane dogfights. One device is enough: no account, no network,
no purchases, no ads.

ONE DEVICE: launch and tap PLAY. Within seconds you fly a round against
bots (right thumb: the stick steers; left thumb: the round buttons fire).
First to 3 kills wins the round; HOME (top corner) returns to the start
screen. The game works offline and in airplane mode.

LOCAL MULTIPLAYER (optional): tap PARTY on two nearby iPhones or iPads and
accept the Local Network prompt. They pair in about 10 seconds; tap READY
on both. The host can add bots with + BOT. Local Network and Bluetooth are
used only to find nearby players and are never requested before PARTY.

Anonymous gameplay statistics (Unity Gaming Services Analytics, no IDFA,
no tracking) can be switched off in Settings: STATS OFF.
```

## Screenshots (landscape)
- iPhone 6.9": 2868×1320 (required set).
- iPad 13": 2732×2048, only if the iPad passes the device check (plan 33
  R5); otherwise the build is iPhone-only.
- Five shots: dogfight against bots with an explosion, start screen with
  PLAY / PARTY, hangar on the WEAPON tab, PLANE tab, service record
  (rank + medals). All from one device: no second phone needed.
- What to capture and how to resize: `Prompts/34-SCREENSHOTS_HANDOFF.md`.

## App preview video (optional)
PLAY → a round against bots, under 30 s for the store. For the review
notes no video is needed any more: one device shows everything.
