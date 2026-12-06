<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# App-Store-Review — Arbeitsnotizen zur Einreichung

Arbeitsdokument für die Einreichung der Reporter-App im iOS App Store. Es
bündelt die Antworten und Begründungen, die App Store Connect bzw. das
App-Review-Team verlangen. Die öffentliche Datenschutzerklärung liegt in
[`docs/privacy-policy.md`](privacy-policy.md).

## Datenschutz-URL

In App Store Connect als Datenschutz-URL (Pflichtfeld, auch bei „keine
Datensammlung") die GitHub-URL von `docs/privacy-policy.md` auf dem
**Default-Branch** des Repositories hinterlegen, z. B.:

```text
https://github.com/<owner>/<repo>/blob/<default-branch>/docs/privacy-policy.md
```

Die Erklärung ist zweisprachig (Deutsch primär, englische Sektion); Kontakt
ist die in der App hinterlegte Adresse `mstromberg84+reporter@gmail.com`
(`DebugReportRecipient` in `Directory.Build.props`).

## App-Datenschutz (Privacy Label) — Antworten

| Frage | Antwort | Begründung |
|-------|---------|------------|
| Sammelt die App Daten? | **Nein** | Alle Inhalte und Einstellungen liegen lokal in SQLite (`ReporterDbContext`); es gibt kein eigenes Backend, keine Telemetrie, kein Tracking. |
| Tracking im Sinne der ATT-Definition? | **Nein** | `NSPrivacyTracking = false` im Privacy-Manifest (`Platforms/iOS/Resources/PrivacyInfo.xcprivacy`); kein ATT-Prompt nötig. |
| Gesammelte Datentypen | **keine** | `NSPrivacyCollectedDataTypes` ist im Manifest ein leeres Array. |
| Required-Reason-APIs | deklariert | `NSPrivacyAccessedAPITypes`: FileTimestamp `C617.1`, SystemBootTime `35F9.1`, DiskSpace `E174.1`, UserDefaults `CA92.1` (.NET-Laufzeit/MAUI berühren diese APIs). |

Hinweis: Der vom Anwender ausgelöste **Debugbericht** (E-Mail an
`mstromberg84+reporter@gmail.com`) ist ein bewusster Versand durch den
Anwender selbst — er fällt unter Apples Ausnahme für „optionaler, vom
Anwender initiierter Kontakt" und ändert die Antwort „keine Datensammlung"
nicht. Inhalt des Berichts siehe Datenschutzerklärung.

## Datenspeicherung / iCloud-Backup (iOS Data Storage Guidelines)

Die App hält ihre lokale SQLite-Ablage in zwei Dateien getrennt:

- `reporter.db` — Nutzerdaten (Abonnements, Kategorien, Stichwort-Filter,
  Einstellungen, Lese- und Merkstatus). **Nicht** vom iCloud-Backup
  ausgeschlossen: Diese Daten sind nicht wiederherstellbar und müssen eine
  Geräte-Wiederherstellung überstehen.
- `reporter-content.db` — re-downloadbare Artikelinhalte und lokal
  gespeicherte Artikelbilder (`item_contents`-Tabelle, Spalten
  `content`/`image_data`/`image_content_type`/`image_url`; Bilder bis 5 MB).
  Vom iCloud-Backup ausgeschlossen
  (`NSUrl.IsExcludedFromBackupKey` inkl. `-wal`-/`-shm`-Sidecars, gesetzt
  durch `BackupExclusionService` in `App.OnStart`): Inhalte und Bilder sind
  online erneut abrufbar und würden sonst nur die iCloud-Quota belasten — das
  entspricht den iOS Data Storage Guidelines (nur nicht reproduzierbare
  Nutzerdaten gehören ins Backup). Nach einem Restore ohne Content-Datei
  lädt der Sync fehlende Inhalte und Bilder automatisch nach
  (Content-/Bild-Backfill im `FeedSyncService`).

## ATS-Begründung (`NSAllowsArbitraryLoads`)

`Platforms/iOS/Info.plist` setzt `NSAppTransportSecurity →
NSAllowsArbitraryLoads = true`. **Begründung für das Review-Team:**

> The app is a user-driven RSS/Atom reader. Users enter arbitrary feed URLs;
> some feed servers and images referenced inside articles are only reachable
> over plain HTTP. `NSExceptionDomains` cannot cover arbitrary, user-defined
> hosts, so `NSAllowsArbitraryLoads` is required for the app to fulfil its
> purpose. All user content stays on the device (local SQLite storage); the
> app itself runs no backend.

(Kurzfassung steht bereits in `docs/help/anwendung/architektur.md` — dieser
Abschnitt ist die für den Review-Dialog bestimmte konsolidierte Fassung.)

## Transportsicherheit für Klartext-Feeds (Issue #226)

Die Klartext-Ausnahme ist durch mehrere produktseitige Schutzmaßnahmen
eingegrenzt — relevante Erläuterungen für den Review-Dialog:

- **Nutzerbestätigte HTTPS-Präferenz:** Beim Hinzufügen oder Bearbeiten einer
  expliziten `http://`-Feed-URL prüft die App einmalig pro Nutzeraktion
  (`FeedHttpsUpgradeService`, GET mit 5-s-Timeout), ob dieselbe URL per HTTPS
  einen gültigen Feed liefert. Nur nach sichtbarer Bestätigung durch den
  Anwender wird die HTTPS-Variante gespeichert; bei Ablehnung oder
  Fehlschlag bleibt der Klartext-Feed voll funktionsfähig. Die Probe läuft
  ausschließlich in diesen beiden interaktiven Pfaden — niemals im
  Hintergrund-Sync.
- **Redirect-Kontrolle:** Redirects werden nicht mehr vom System-Handler
  blind gefolgt, sondern von einem eigenen Loop (`FeedTransportHandler`,
  `HttpClientHandler.AllowAutoRedirect = false`) mit einer Schema-Matrix:
  `http→http`, `http→https` und `https→https` werden gefolgt; **jeder
  HTTPS→HTTP-Übergang wird verweigert** — auch indirekt, wenn ein früherer
  Hop der Kette HTTPS war. Solche Downgrades enden als persistierter,
  sichtbarer Feed-Fehler (`HttpsDowngradeBlocked`). Maximal **5 Redirect-Hops**
  (vorläufige Sicherheitsbegrenzung; Tuning/Feinschliff gehört zu Issue
  **#227**, nicht zu diesem Change). Ziele außerhalb von `http(s)` werden
  nicht gefolgt; `Authorization`/`Cookie`/`Proxy-Authorization` werden bei
  Originwechsel nicht mitgesendet. Fehlermeldungen enthalten nur
  Schema/Host/Port — niemals Pfad, Query oder Credentials.
- **Transparenz:** Cleartext-Feeds tragen eine sichtbare, nicht interaktive
  Markierung „Unverschlüsselt (HTTP)" auf der Feed-Karte und in der
  Detailansicht (abgeleitet aus dem gespeicherten URL-Schema, keine
  Datenbankmigration).
- **Artikel-Subressourcen:** Die CSP der Artikelansicht ist von `img-src *`
  auf `img-src https: data: blob:` verschärft — Klartext-Nachladebilder in
  Artikeln werden im WebView blockiert. Das erste Artikelbild wird online
  wie offline als lokale `data:`-Kopie eingebettet, sofern es beim Sync
  heruntergeladen werden konnte.
- **Native Bildanzeigen:** Native `Image`-Controls erhalten keine entfernten
  HTTP(S)-URLs mehr, weil ihre Plattform-Loader Redirects außerhalb der
  gemeinsamen Transport-Pipeline folgen könnten. Listen zeigen Artikelbilder
  ausschließlich aus bereits durch diese Pipeline geladenen lokalen Bytes;
  andernfalls erscheint der Initialen-Fallback. Remote-Favicons werden nicht
  plattformseitig nachgeladen. Die positive `SecureRemoteImageUrl`-Sperre
  lässt nur eindeutig lokale bzw. inline `data:`-Quellen für native Anzeige
  durch und verwirft `http` wie `https`.

**Restrisiken (bewusst akzeptiert):** Feed-Abruf und Feed-Suche bleiben für
vom Anwender ausdrücklich eingegebene Klartext-URLs unverschlüsselt —
inhaltslesbar und manipulierbar im Netz; dafür existiert die sichtbare
Markierung. Die 5-Hop-Grenze ist eine vorläufige Schranke ohne
nutzerseitige Konfiguration (#227).

**Mac Catalyst / #231:** Die Maßnahmen gelten plattformübergreifend — auch
unter Mac Catalyst — weil sie im gemeinsamen `HttpClient`/
`FeedTransportHandler` stecken; die ATS-Ausnahme bleibt dort unverändert und
gleichermaßen dokumentiert. Neue Fehlermeldungen und Protokolltexte dieses
Changes enthalten keine Pfade, Queries oder Credentials; die übergreifende
Reduktion sensitiver URL-Bestandteile in Debugberichten bleibt Issue **#231**
vorbehalten.

## Review-Hinweis: kein Login, Demo-Inhalt

> The app requires **no sign-in and no account**. On first launch it seeds a
> demo category „News" and the Apple Newsroom feed
> (`https://www.apple.com/newsroom/rss-feed.rss`) via `DemoContentService`,
> so the reviewer sees a populated reader immediately. All features can be
> exercised without credentials.

Hintergrund: `FirstRunState.ShouldSeedDemoContent` steuert den einmaligen
Seed in `App.OnStart` (Unterdrückung über `REPORTER_DISABLE_DEMO_SEED` in
E2E-/CI-Läufen).

## Altersfreigabe — Empfehlung

Empfehlung: **12+**, ggf. **17+** je nach Apples Auswertung der Fragen zu
nutzergenerierten/unkontrollierten Inhalten.

- „Unrestricted web access" entfällt: Externe Links im Artikel-WebView
  werden nicht in der App geöffnet, sondern an den System-Browser delegiert
  (`WebViewNavigationGuard.DecideAction` → `CancelAndOpenExternally` →
  `Browser.OpenAsync`, `BrowserLaunchMode.SystemPreferred`).
- Dennoch bleiben anwenderbestimmte Feed-Inhalte fachlich nicht
  kontrollierbar — die Fragen zu „user-generated content" /
  „uncontrolled content" wahrheitsgemäß **bejahen**.
- Die finale Einstufung obliegt dem Einreichenden.

## iPad-Entscheidung (beschlossen: Variante B)

**Beschluss:** iPad ist in dieser Einreichung **kein** Target —
`UIDeviceFamily` in `Platforms/iOS/Info.plist` steht auf `[1]` (nur iPhone)
und `UISupportedInterfaceOrientations~ipad` wurde entfernt.

**Begründung:** Ohne verifizierbaren macOS-/iPad-Zugriff wäre ungeprüfter
iPad-Support (v. a. `DisplayActionSheetAsync`-Popover in `FeedsPage`/
`CategoriesPage`) das größere Review-Risiko. Die App ist noch nicht
veröffentlicht; `2` kann mit durchgeführter iPad-Verifikation später
zurückkehren.

**Konsequenz in App Store Connect:** Es werden nur iPhone-Screenshots
benötigt (keine iPad-13″-Pflicht).

## App-Icon-Verifikation (ITMS-90717)

Apple lehnt App-Icons mit Alpha-Kanal/Transparenz ab (ITMS-90717).

- **Generiertes Asset:** Die Prüfung des generierten PNG in
  `Assets.xcassets` erfordert einen iOS-Build auf macOS und steht dort als
  Folgeschritt aus (`scripts/iOS-Deployment.ps1 -Action build`).
- **Statische Verifikation der Quellen (durchgeführt):**
  - `src/Reporter/Resources/AppIcon/appicon.svg` — einziges Element ist
    `<rect fill="#1e293b">` über die volle 456 × 456-Fläche: komplett
    opaker Hintergrund, kein Alpha-Kanal in der Quelle.
  - `src/Reporter/Resources/AppIcon/appiconfg.svg` — Vordergrund mit
    `fill="none"` am Root; transparente Bereiche werden von der
    `MauiIcon`-Fläche gedeckt.
  - `src/Reporter/Reporter.csproj` Zeile 60 —
    `<MauiIcon … Color="#1e293b" />` setzt den opaken Hintergrund beim
    Generieren der `Assets.xcassets`-PNGs.

**Ergebnis:** Die Quellen garantieren ein Alpha-freies Icon; die
Abschlussprüfung am generierten PNG ist dokumentiert als macOS-Folgeschritt.

## Build-SDK-Anforderung (ITMS-90725)

Apple hat für Build 331 (Version 0.8.0) die Warnung **ITMS-90725**
ausgesprochen: Das Binary wurde mit dem iOS-26.5-SDK erstellt. **Ab
April 2027** müssen iOS-Uploads mit dem **iOS-27-SDK oder neuer**
gebaut sein — enthalten in Xcode 27 oder neuer, jeweils als
Release-Version (Beta-Xcode-Builds lehnt der Store ab).

Ursache: Build 331 entstand noch aus dem .NET-10-Stand
(`Microsoft.iOS.Sdk 26.5.x` → `iphoneos26.5`). Die Umstellung auf SDK
≥ 27 ist in der Pipeline verankert und wird vor jedem Upload erzwungen:

- **Runner-Image:** Beide `package-ios`-Jobs (`staging-ci.yml`,
  `release.yml`) laufen auf dem Label `xcode-27` — das einzige
  GitHub-Image mit Xcode 27.x (27.0/27.1/27.2). `macos-latest`
  enthält kein Xcode 27.
- **Xcode-Auswahl:** Die Composite-Action `package-ios` aktiviert im
  ersten Schritt (`Select Xcode`) `/Applications/Xcode_27.2.app` über
  `DEVELOPER_DIR` (Input `xcode-path`) — Default des Images ist
  Xcode 27.1, das gepinnte Pack `Microsoft.iOS.Sdk 27.2.11039`
  (Input `ios-workload-version`) verlangt exakt Xcode 27.2. Der
  explizite Pfad schließt zugleich die seit Image-Version 20261119
  mitgelieferte Xcode-27.3-Beta aus (`Xcode_*_beta.app`).
- **SDK-Gate:** Der Schritt `Verify built SDK version` liest
  `DTSDKName`/`DTPlatformVersion`/`DTXcode` aus der `Info.plist` der
  erzeugten `.ipa` und lässt den Job **vor** dem TestFlight-Upload
  fehlschlagen, wenn `DTSDKName` nicht `iphoneos` ≥ 27 ist.
- **Manueller Pfad:** `scripts/iOS-Deployment.ps1` verlangt bei
  `store` vor dem Build exakt Xcode 27.2 als Release-Version auf dem
  Build-Mac (`Assert-RequiredXcodeVersion` — Beta-Toolchains werden an
  der `xcodebuild`-Ausgabe bzw. dem `xcode-select`-Pfad erkannt und
  abgelehnt; zeigt `xcode-select` nicht auf
  `<Xcode>.app/Contents/Developer`, z. B. auf die Command Line Tools,
  wird ebenfalls hart abgebrochen) und validiert bei `store`/`upload`
  die SDK-Metadaten der
  `.ipa` in `Invoke-IpaValidation` (`DTSDKName` ≥ `iphoneos27`; eine
  Beta-Herkunft der `.ipa` ist aus den Metadaten nicht zuverlässig
  ablesbar — dort bleibt die serverseitige Ablehnung durch
  App Store Connect die letzte Sicherung).

- **Scene-Lifecycle:** Das iOS-27-SDK verlangt zusätzlich den
  UIKit-Scene-Lifecycle — `Platforms/iOS/Info.plist` (und präventiv
  `Platforms/MacCatalyst/Info.plist`) deklariert das
  `UIApplicationSceneManifest` mit der MAUI-Standardkonfiguration
  `__MAUI_DEFAULT_SCENE_CONFIGURATION__`, passend zum
  `SceneDelegate` (`MauiUISceneDelegate`). Der Build-Check
  `MT7199` erzwingt das Manifest bereits zur Compile-Zeit; ohne es
  würde die App unter iOS 27 beim Start abstürzen.

**Nachweis:** Die Gate-Ausgabe im `package-ios`-Job-Log
(`DTSDKName=iphoneos27.x`); die Store-Akzeptanz ohne ITMS-90725
bestätigt der nächste reguläre RC-/Release-Upload.

## Upload-Tooling (`iTMSTransporter`)

`xcrun altool` (deprecated) wurde in `scripts/iOS-Deployment.ps1` durch
`iTMSTransporter` ersetzt: Upload per `-m upload`, Remote-Validierung
per `-m verify`. Beide nutzen dieselbe API-Key-Authentifizierung
(`-apiKey`/`-apiIssuer`) und denselben Schlüsselsuchpfad
`~/.appstoreconnect/private_keys/` — `Copy-ApiKeyToMac` bleibt unverändert.
Seit Xcode 16 liefert Xcode `iTMSTransporter` nicht mehr mit; das Skript
löst das Binary aus der Transporter-App
(`/Applications/Transporter.app/Contents/itms/bin/iTMSTransporter`) mit
`xcrun -f`-Fallback für ältere Xcode-Versionen auf. Fehlt das Werkzeug,
bricht der Upload mit Installationshinweis ab; `-m verify` entfällt dann
dokumentiert mit Warnung — die lokale
`codesign`-/`embedded.mobileprovision`-Prüfung läuft weiter, und der
Upload validiert serverseitig.
