<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: UI, Lokalisierung, Plattform und Dokumentation

## UI-Anzeige des Feed-Status

### `src/Reporter/Views/FeedsPage.xaml` (Feed-Liste)

- Seitenlayout: `Grid` mit `RowDefinitions="Auto,*"` (Z. 14) — Liste füllt den Rest, keine `ScrollView`-Verschachtelung.
- `CollectionView` für `SearchResults` (Z. 69–123) und `Feeds` (Z. 144 ff.) jeweils kartenbasiert (`Border`-Karten), Aktionen per `TapGestureRecognizer` (`OnSearchResultTapped` Z. 82, `OnFeedTapped` Z. 156) — entspricht den Mobile-UI-Regeln.
- Health-Badge pro Feed-Karte: farbiger Punkt (`BoxView`) + Label, gesteuert über `DataTrigger` auf `HealthStatus`-Werte `OK`/`Warning`/`Error` (Z. 216–291); Texte aus `AppResources.HealthStatusOkLabel`/`WarningLabel`/`ErrorLabel`.
- Dark Mode durchgängig über `AppThemeBinding` (30 Vorkommen).
- Es gibt **keine Kennzeichnung des URL-Schemas/Transports** (http vs. https) auf den Karten.

### `src/Reporter/Views/FeedDetailPage.xaml` + `.xaml.cs`

- Health-Badge im Header analog zur Liste (`DataTrigger` Z. 131–164, `AppThemeBinding` 28 Vorkommen).
- Aktionen über `DisplayActionSheetAsync` (`FeedDetailPage.xaml.cs` Z. 123): Refresh, Rename, ChangeCategory, Edit, bei `Error`/`Warning` zusätzlich **ButtonShowMessage** (Z. 116–120) — zeigt `GetFeedMessage(feed)` per `DisplayAlertAsync` (Z. 243–250): lokalisierte Kind-Kategorie + rohe technische Meldung.
- Edit-Sheet mit URL-`Entry` (`EditUrlEntry`); Fokus-Logik in `OnViewModelPropertyChanged` (Z. 252–258).

### `src/Reporter/ViewModels/ArticleDetailViewModel.cs` / `ArticleDetailPage`

- Z. 355: `ArticleHtmlSanitizer.Sanitize(Item?.ContentHtml, forOffline: !IsOnline, localImage: Item?.Image)`; Z. 363: `ArticleHtmlBuilder.Build(...)` → `HtmlSource` für `HtmlWebViewSource`.
- Online bleiben Remote-`<img>`-URLs bestehen und werden vom WebView geladen (CSP `img-src *`); offline werden Bilder entfernt bzw. durch das lokal gespeicherte `data:`-Bild ersetzt.

## Lokalisierungsmechanismus

- Ressourcen: `src/Reporter.Core/Resources/Strings/AppResources.resx` (en, neutral) + `AppResources.de.resx` + generierter `AppResources.Designer.cs`; Zugriff in XAML über `x:Static strings:AppResources.*` und in C# über `AppResources.*`.
- Sprachsteuerung: `src/Reporter.Core/Localization/AppCulture.cs` — `ResolveCulture`/`Apply` mappen den persistierten Settings-Wert (`system`/`de`/`en`, `SettingsValues.Language*`) auf die prozessweite `CurrentUICulture`; angewendet beim Start in `MauiProgram.ApplyPersistedLanguage` (Z. 204–218).
- Vorhandene feed-bezogene Keys (beide Sprachen, resx Z. 596–617): `FeedErrorKindInsecureHttpBlocked`, `FeedErrorKindHttpStatus`, `FeedErrorKindNetwork`, `FeedErrorKindParse`, `FeedErrorKindUnknown`, `FeedWarningKindNoItems`, `FeedWarningKindNoRecentItems`, `FeedWarningKindUnknown`; außerdem `HealthStatusOkLabel`/`HealthStatusWarningLabel`/`HealthStatusErrorLabel`, `FeedMessageDetailsTitle`, `ButtonShowMessage`, `ErrorFeedUrlInvalid`, `ErrorFeedDuplicate`, `FeedSearchUnavailable(Retry)`, `OfflineHint`.
- **Keine vorhandenen Keys für eine HTTP-Transport-Kennzeichnung.**

## iOS-/MacCatalyst-ATS-Konfiguration

### `src/Reporter/Platforms/iOS/Info.plist`

- `NSAppTransportSecurity → NSAllowsArbitraryLoads = true` (kein Kommentar im Plist, keine `NSExceptionDomains`).
- `CFBundleLocalizations`: `en`, `de`; `UIDeviceFamily` = `[1]` (nur iPhone, beschlossen in `docs/app-store-review.md`); `UIBackgroundModes` = `fetch` + BGTask `de.martinstromberg.reporter.feedrefresh`.
- Privacy-Manifest: `src/Reporter/Platforms/iOS/Resources/PrivacyInfo.xcprivacy` (laut `docs/app-store-review.md`).

### `src/Reporter/Platforms/MacCatalyst/Info.plist`

- Ebenfalls `NSAppTransportSecurity → NSAllowsArbitraryLoads = true`; `UIDeviceFamily` = `[2]`(iPad-Eintrag im Catalyst-Kontext); keine weiteren ATS-Ausnahmen.

## Dokumentation

- `docs/app-store-review.md` — Abschnitt **„ATS-Begründung (`NSAllowsArbitraryLoads`)"** mit vorgefertigter englischer Review-Begründung (nutzerbestimmte Feed-URLs, HTTP-only-Server, kein Backend); Abschnitt zu WebView/`WebViewNavigationGuard` unter „Altersfreigabe"; Datenspeicherungs-/Backup-Abschnitt erwähnt Bild-Downloads bis 5 MB.
- `docs/help/anwendung/mobile-ui-design.md` — verbindliche Mobile-UI-Checkliste (390 × 844 pt, keine horizontalen Tabellen, Touch-Ziele ≥ 44 × 44 pt, kartenbasierte Listen, `TapGestureRecognizer` + `DisplayActionSheet`/`SwipeView`, keine ScrollView-Verschachtelung, `AppThemeBinding`); verweist auf `design-draft/.../screen.png`.
- `design-draft/feeds_health_status/` (inkl. Dark-Mode-Variante) — vorhandener Design-Entwurf für den Feed-Health-Status.
- `docs/help/anwendung/architektur.md` — Kurzfassung der ATS-Begründung (lt. `app-store-review.md` selbst referenziert).
- `docs/help/anwendung/synchronisation.md`, `feed-suche-technisch.md`, `feeddetailansicht-technisch.md`, `artikeldetailansicht.md` — fachliche/technische Nutzerdoku der betroffenen Abläufe.
- `docs/RELEASE_NOTES.md` — Release-Notes-Prozess vorhanden.
- Es existiert **keine** Redirect-Matrix-Dokumentation.

## E2E-/UI-Testinfrastruktur

- `src/Reporter.E2ETests/` — FlaUI.UIA3-basierte Windows-UI-Tests (`net11.0-windows10.0.19041.0`); `ReporterAppFixture` startet `Reporter.exe` (über `REPORTER_APP_PATH`) mit isolierten SQLite-Datenbanken (`REPORTER_DB_PATH`), `REPORTER_DISABLE_DEMO_SEED` und `REPORTER_FEEDSEARCH_ENDPOINT` gegen den in-prozessigen `StubFeedServer` (Kestrel, **nur http** auf `127.0.0.1`); vorhandene Suiten: `SmokeTests`, `FeedDetailTests`, `ArticleImageTests`, `ArticleLinkTests`, `ArticleTagsTests`, `DemoSeedTests`, `RetentionCleanupE2ETests`, `UnreadPacketTests`; Hilfen: `E2EPageHelpers`, `UiRetry`, `FlakyAttribute`, `FeedDbAssertions`.
- Skript `scripts/Run-E2ETests.ps1` — baut Debug-Windows-App und führt die E2E-Suite aus; erfordert interaktive Windows-Desktop-Session.
- `scripts/iOS-Deployment.ps1` + `scripts/iOS-Deployment.md` — iOS-Build/Simulator/Device/Store-Deployment inkl. Screenshot-Funktion (Simulator-Nachweis laut AGENTS.md); Simulator-/Geräte-Nachweise erfordern macOS-Umgebung.
- Test-Kategorien: `Category=OsInterface` (deterministische Lane) und `Category=Flaky` via `OsInterfaceAttribute`/`FlakyAttribute` in `src/Reporter.Tests`.
