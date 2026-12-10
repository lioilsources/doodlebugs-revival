# Google Play — Doodlebugs Revival 3.0

Podklady pro Play Console (plán `Prompts/33`). Účet je firemní: AAB jde
z interního testu rovnou do produkce, uzavřený test s 12 testery neplatí.
Hra i obchod ve 45 jazycích.

## Texts
Title, short and full description: `fastlane/metadata/android/<locale>/`
(en-US source, 45 locales, Play locale codes such as `iw-IL`, `es-419`).
Limits: `tools/l10n/check_catalogues.py`.

## Graphics
- Icon 512×512 PNG, feature graphic 1024×500: `tools/store/fit_screenshots.py --play-art`.
- Phone screenshots: 2-8, 16:9 landscape (1920×1080).
- 7" and 10" tablet screenshots: optional; skip unless an Android tablet is at hand.

## Store settings
- Category: Games / Arcade. Tags: Arcade, Action, Multiplayer.
- Contact e-mail: business@olin.now. Website: https://olin.now/doodlebugs.
- Privacy policy: https://lioilsources.github.io/doodlebugs-revival/privacy.html

## App content (questionnaires)
- Privacy policy: the URL above.
- Ads: no ads.
- App access: all functionality is available without special access.
- Content rating (IARC): violence - cartoon or fantasy, mild; no user
  communication, no purchases, no location sharing. Expect PEGI 7 / ESRB E10+.
- Target audience: 13 and over (not designed for children; avoids the
  Families policy).
- Data safety: no data collected, no data shared. Permissions (Bluetooth,
  nearby Wi-Fi devices, location on Android 12 and older) are used only to
  find nearby players; nothing leaves the device.
- Government apps, financial features, health: no.

## Release
1. Create the app (game, free), fill the sections above.
2. Testing -> Internal testing: upload `doodlebugs-signed.aab` from the
   `doodlebugs-android-aab` artefact of the tag, add yourself as tester,
   install from the Play link once.
3. Enrol in Play App Signing (Google-generated key); our key stays the
   upload key.
4. Promote the release to Production, countries: all. First review of a new
   app can take up to a week.
