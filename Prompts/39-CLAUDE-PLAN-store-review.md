# 39 – Žádost o hodnocení v obchodě

**Stav:** `[wip]`. Implementováno 19. 12. 2026, na zařízení zatím neověřeno.

**Zadání:** Olin, 19. 12. 2026: chce po úspěšných momentech občas zobrazit
systémový dialog s hvězdičkami, aby appka sbírala recenze, a to ve všech
appkách. Pravidla převzatá z balíčku `ol1n_liveops` (Flutter appky):
https://github.com/lioilsources/ol1n_liveops

## Rozhodnutí

| # | Rozhodnutí | Kdo |
|---|---|---|
| R1 | Hvězdičky kreslí systém: iOS `Device.RequestStoreReview()`, Android Google Play In-App Review. Vlastní dialog, předotázka ani odměna za hodnocení nejsou povolené. | Olin (pravidla liveops) |
| R2 | Úspěch = vyhrané kolo (sólo i party). „Dokončená úroveň“ z pravidel se počítá jako `stats.roundsWon`. | Claude |
| R3 | Žádost jde 1,5 s po zobrazení výsledků vyhraného kola. Nikdy při startu, po prohře ani z tlačítka. Když kolo udělí medaili, žádost se v tom kole přeskočí, protože systémový dialog by překryl oznámení. | Claude |
| R4 | „Chyba“ = výjimka zachycená přes `Application.logMessageReceived`. Pády nativního kódu hra nevidí (crash reporting nemáme). | Claude |
| R5 | V Nastavení je tlačítko RATE GAME / OHODNOTIT (`settings.rate_app`), které otevře stránku appky v obchodě. Na desktopu chybí. | Olin (pravidla liveops) |

## Pravidla (všechna musí platit)

| Pravidlo | Konstanta v `StoreReview` |
|---|---|
| aktivita aspoň ve 3 různých dnech | `MinActiveDays` |
| aspoň 5 vyhraných kol | `MinRoundsWon` |
| aspoň 2 dny od instalace | `MinDaysSinceInstall` |
| relace aspoň 60 s | `MinSessionSeconds` |
| 14 dní bez výjimky | `ErrorFreeDays` |
| aspoň 120 dní od poslední žádosti | `MinDaysBetweenRequests` |
| méně než 3 žádosti za 365 dní | `MaxRequestsPerYear` |
| na nové verzi až od jejího druhého aktivního dne | `MinVersionActiveDays` |

U profilů starších než tato funkce se jako datum instalace bere první
dokončené kolo (`firstSuccessAt`), jinak okamžik prvního spuštění nové verze.

## Soubory

- `Scripts/Meta/StoreReview.cs`: pravidla, počítání dnů a verzí, volání obchodu, `OpenStorePage`.
- `Scripts/Meta/PlayerProfile.cs`: sekce `review`, která se jen přidává, takže schéma zůstává v2.
- `Scripts/Meta/ProfileRecorder.cs`: po vyhraném kole bez medaile volá `StoreReview.OnRoundWon()`.
- `Scripts/UI/SettingsOverlay.cs`: tlačítko RATE nad CLOSE. Karta je na mobilu vysoká 380 místo 320.
- `Assets/Plugins/Android/DoodlebugsReview.java` a `mainTemplate.gradle`: `com.google.android.play:review:2.0.2`.
- Všech 45 katalogů obsahuje klíč `settings.rate_app`.

## Události

- `review_request` (`rounds_won`, `active_days`, `request_count`): žádost odešla. Zda se dialog opravdu ukázal, rozhoduje obchod a hra to nezjistí.
- `rate_open`: hráč klepl na RATE v Nastavení.

## Ověření

1. Licence-free kompilace (iOS, Android, macOS), `tools/l10n/check_catalogues.py`.
2. Editor: po vyhraném kole se v logu objeví `[StoreReview] not now: …` s důvodem.
3. Android z Firebase: In-App Review se z buildu mimo Play neukáže, ověřuje se přes Play internal app sharing. RATE otevře Play.
4. iOS z TestFlightu: `RequestStoreReview` dialog v TestFlightu nezobrazí, to je chování Applu. RATE otevře App Store na psaní recenze.

## Rizika

- Android závislost `review:2.0.2` vedle Play Services Nearby v `mainTemplate.gradle`. Kolize tříd se ukáže až v buildu Androidu na CI.
- Systém sám omezuje počet zobrazení (iOS 3× za rok), proto `review_request` není totéž co zobrazený dialog.
