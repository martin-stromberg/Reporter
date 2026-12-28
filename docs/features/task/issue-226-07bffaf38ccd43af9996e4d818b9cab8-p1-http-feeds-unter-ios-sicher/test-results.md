<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Test-Ergebnisse

Kontext: Issue #226 — HTTP-Feeds unter iOS sicher, transparent und HTTPS-bevorzugt. Produktivcode in `Reporter.Core`/`Reporter` (Redirect-Handler, HTTPS-Upgrade-Service, ViewModel-/Page-Integration, HTTP-Chip, Sanitizer/CSP), dazu Unit-/Integrations- und E2E-Tests sowie Dokumentation.

## Ergebnis

**Status:** Keine Fehler in den automatisiert ausführbaren Lanes. Zwei externe Punkte bleiben ausdrücklich offen und werden nicht als erbracht behauptet: der manuelle iOS-Nachweis (`IOS-HTTPS-MANUAL-VERIFY`) und der vorbestehende npm-Audit-Befund der Release-Toolchain (separat als Issue #228 erfasst).

## Automatisierte Suites

| Suite | Befehl | Ergebnis |
|-------|--------|----------|
| Unit-/Integrationstests | `dotnet test src/Reporter.Tests/Reporter.Tests.csproj -c Debug` | **918/918 bestanden**, 0 fehlgeschlagen, 0 übersprungen |
| Release-Build mit Warnungen als Fehler | `scripts/Run-StaticChecks.ps1 -Check Build -SkipRestore` | **bestanden**, 0 Warnungen, 0 Fehler |
| E2E-Testprojekt | `dotnet build src/Reporter.E2ETests/Reporter.E2ETests.csproj -c Debug` | **bestanden**, 0 Warnungen, 0 Fehler |
| FlaUI-E2E-Gesamtsuite | `dotnet test src/Reporter.E2ETests/... -c Debug` | **44/44 bestanden** (finaler Gesamtlauf nach Testhärtung, Exit 0) |
| Node-Tests der Release-Skripte | `npm test` | **36/36 bestanden** |
| `scripts/devtools/TestFeedServer.py` | `python -m py_compile` | fehlerfrei |
| Format-Check | `scripts/Run-StaticChecks.ps1` / `dotnet format --verify-no-changes` | bestanden |
| Lizenzheader-Check | `node scripts/add-license-headers.mjs --check` | bestanden (`0 file(s) missing a license header`) |
| NuGet-Security-Scan | `dotnet list package --vulnerable --include-transitive` | keine verwundbaren Pakete |
| npm-Security-Scan | `npm audit --package-lock-only --audit-level=high` | **vorbestehender upstream Blocker**, siehe unten |

### Security-Check-Befund (vorbestehend, upstream, Issue #228)

`npm audit --package-lock-only --audit-level=high` meldet 16 Befunde (14 moderate, 2 high) in der npm-basierten Release-Toolchain. Der Befund ist nicht durch diesen Change entstanden und nicht in ihm lösbar:

- `package.json` und `package-lock.json` sind in diesem Change unverändert; der Basis-Stand ist identisch betroffen.
- Die verwundbare Kette ist `semantic-release@26.0.1` → `@semantic-release/npm@14.0.0-beta.2` → `npm@12.2.3` mit gebündeltem `tar@7.5.22`/`minimatch`.
- Es handelt sich um **bundled dependencies** des npm-Pakets; npm-`overrides` greifen dort nicht.
- `npm@12.2.3` ist weiterhin der neueste verfügbare npm-Release; auch `@semantic-release/npm@14.0.0-beta.3` deklariert weiterhin `npm ^12.2.1` und löst daher kein fixed npm-Release aus.
- Die einzige von `npm audit` angebotene Korrektur ist ein Breaking-Downgrade von `semantic-release` auf 21.x und damit keine neutrale Nachrüstung in diesem Issue.
- Der eigenständige Toolchain-Befund ist als Issue **#228** erfasst.

Format-, Lizenzheader-, NuGet-Security- und Static-Analysis-Checks laufen einzeln mit Exit-Code 0 grün; der ungefilterte Gesamtlauf `Run-StaticChecks.ps1` endet mit Exit-Code 1 ausschließlich an diesem npm-Audit-Gate.

## Zentrale hermetische Testabdeckung

Neue/angepasste Testklassen des Changes (Auswahl):

- `FeedTransportHandlerTests_Redirects` — vollständige Redirect-Matrix (`http→http`, `http→https`, `https→https`, `https→http` same/cross-host, Ketten-Downgrade, Überlauf, Nicht-http-Ziele).
- `FeedTransportHandlerTests_RequestCloning` — Methodenregeln, Content, Header, `Version`/`VersionPolicy`/Options, Dispose, Cancellation.
- `FeedTransportHandlerTests_Redaction` — Userinfo/Query/Token/Port/IDN werden aus Sicherheitsmeldungen herausgehalten.
- `FeedHttpsUpgradeServiceTests_UrlFormation` / `…_ProbeResults` — Schema-Tausch, Ports, Probe-Ergebnisse, Timeout und externe Cancellation.
- `FeedsViewModelTests_HttpsUpgrade` / `FeedDetailViewModelTests_HttpsUpgrade` — Zustimmung/Ablehnung/Fehlschlag/offline, keine erneute Probe bei unveränderter Adresse, keine Persistenz oder Dialogwirkung nach Sheet-/Page-Abbruch.
- `SecureRemoteImageUrlTests` — native Bildanzeigen erhalten keine entfernten HTTP(S)-Quellen; lokale/inline Nicht-Netzwerk-Quellen bleiben erlaubt.
- `FeedSearchServiceTests_SecureTransport`, `FeedsViewModelTests_SecureTransportSearch`, `FeedSyncServiceTests_SecureTransport` — sichtbare Downgrade-Behandlung in Suche und Sync inklusive `HttpsDowngradeBlocked` und redaktionssicherer Meldung.
- `FeedListItemTests_Transport`, `FeedSyncErrorKindTests`, `ArticleHtmlSanitizerTests`, `ArticleHtmlBuilderTests`, `ServiceCollectionTests` — Chip-Ableitung, Fehlerklassifikation, Online-Erstbild, CSP (`img-src https: data: blob:`) und DI-Verdrahtung.

## E2E-Abdeckung (FlaUI, Windows)

Neue/angepasste E2E-Artefakte:

- `StubFeedServer` — `/redirect-loop` mit serverseitigem Zähler, `/loop-stats` + Reset, `/redirect-chain` und benannter Zähler für `/images/remote-followup.png`; bewusst HTTP-only.
- `FeedTransportTests` — HTTP-only-Happy-Path ohne Upgrade-Dialog, Chip auf Karte und Detail, erfolgreiche Klartext-Redirect-Kette, Redirect-Loop mit exakt 6 serverseitigen Zugriffen (initial + 5 Hops) und persistiertem Netzwerk-Fehler.
- `ArticleImageTests.RemoteFollowupImage_BlockedByCsp_NotFetched` — das Klartext-Nachladebild erhält nach dem Rendern keinen Serverhit.
- `E2EPageHelpers` — Feed-Karten werden als UIA-`Group` oder `Pane` akzeptiert; nach einem Direct Add wartet die Suite jetzt explizit auf das tatsächliche Schließen des Add-Sheets, damit die noch schließende modale Fläche den folgenden Refresh-Klick nicht verschluckt.

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Happy Path HTTP-only-Feed (kein Dialog, Sync, Chip Karte+Detail) | `FeedTransportTests.InsecureTransportChip_ShownOnCleartextFeedCardAndDetail` | bestanden |
| Redirect-Kette Klartext synchronisiert | `FeedTransportTests.RedirectChain_CleartextHttp_StillSyncs` | bestanden |
| Redirect-Loop exakt 6 Zugriffe, Fehler persistiert | `FeedTransportTests.RedirectLoop_SyncStopsAfterBoundedHops` | bestanden |
| CSP blockiert Klartext-Nachladebild | `ArticleImageTests.RemoteFollowupImage_BlockedByCsp_NotFetched` | bestanden |
| Broken-Image-Endpunkt bricht Sync nicht | `ArticleImageTests.BrokenImage_DoesNotFailSync_StoresNoImage` | isoliert nach Testhärtung bestanden (1/1); im ersten vollständigen Final-Lauf einmalig nicht bestanden, weil der Refresh-Klick während des Add-Sheet-Teardowns verschluckt werden konnte |

Der erste vollständige E2E-Lauf auf dem finalen Produktivcode endete 43/44 mit genau diesem nicht-deterministischen UI-Timingfehler in `BrokenImage_DoesNotFailSync_StoresNoImage`; derselbe Test lief vorher und nach der Testhärtung isoliert erfolgreich. Die Härtung betrifft nur die Teststeuerung (Warten auf geschlossenes Add-Sheet), nicht das Produktverhalten. Der abschließende Gesamtlauf ist oben in der Suite-Tabelle dokumentiert.

## Reale End-to-End-Abnahme (Windows, manuell)

Auf dem realen Windows-Handysize-Fenster **390 × 844 pt** wurde der HTTP-only-Happy-Path mit dem lokalen `TestFeedServer.py` durchgespielt:

1. `http://127.0.0.1:8080/feeds/manual-chip.xml` über die UI hinzugefügt.
2. Die HTTPS-Probe fand keinen TLS-Endpunkt; es erschien kein Upgrade-Dialog.
3. Der Feed blieb unverändert als HTTP-Feed gespeichert und synchronisierte erfolgreich (`In Ordnung`).
4. Der Chip „Unverschlüsselt (HTTP)" war auf der Feed-Karte und in der Detailansicht sichtbar.
5. Das Bearbeiten-Sheet der unveränderten HTTP-Adresse wurde geöffnet; es erfolgte keine erneute Upgrade-Abfrage.

Ergebnis: **Bestanden (manuell, 2026-12-06, Windows-Build aus dem Working Tree)**.

## Sichtprüfung der Abnahme-Screenshots

Alle Abnahme-Screenshots wurden einzeln geöffnet und auf Layout-Defekte geprüft (abgeschnittene Texte/Icons, Überlagerungen, falsche Breiten, Unleserlichkeit). Ergebnis: **Bestanden — keine Layout-Defekte**. sichtbaren Desktop-Ränder an den runden Fensterecken sind Windows-Fenstertransparenz der 390 × 844-pt-Handysize-Aufnahme, keine App-Inhaltsverletzung.

| Datei | Geprüfter Inhalt | Ergebnis |
|-------|------------------|----------|
| `docs/help/anwendung/screenshots/http-transport-markierung/01-feed-list-chip-dark-390x844.png` | Dark Mode, Feed-Karte mit Health-Badge und HTTP-Chip | Bestanden |
| `docs/help/anwendung/screenshots/http-transport-markierung/02-feed-detail-chip-dark-390x844.png` | Dark Mode, Detail-Header mit HTTP-Chip | Bestanden |
| `docs/help/anwendung/screenshots/http-transport-markierung/03-edit-sheet-unchanged-http-dark-390x844.png` | Dark Mode, Bearbeiten-Sheet einer unveränderten HTTP-Adresse ohne erneute Upgrade-Abfrage; Speichern-Button vollständig sichtbar | Bestanden |
| `docs/help/anwendung/screenshots/http-transport-markierung/04-feed-list-chip-light-390x844.png` | Light Mode, Feed-Karte mit Chip | Bestanden |
| `docs/help/anwendung/screenshots/http-transport-markierung/05-feed-detail-chip-light-390x844.png` | Light Mode, Detail-Header mit Chip | Bestanden |

## Reale iOS-End-to-End-Abnahme — Lifecycle-Blocker

**Blocker `IOS-HTTPS-MANUAL-VERIFY`:** Die manuellen Simulator-/Geräte-Nachweise sind in dieser Windows-Umgebung nicht durchführbar. Es steht kein lokaler macOS-Host mit Xcode/iOS-Simulator zur Verfügung. Der über die Benutzerumgebung konfigurierte Remote-Mac wurde mit dem `mac-remote-build`-Verfahren per SSH/BatchMode geprüft; die Verbindung lief in einen Timeout (`ssh exit 255`). Hostname, Benutzer und Port werden hier bewusst nicht als Literale ausgegeben.

Daher werden folgende Nachweise ausdrücklich **nicht** behauptet:

- HTTP-only-Happy-Path unter iOS mit Chip-Screenshots Light/Dark,
- Redirect-Loop-Zählernachweis im iOS-Simulator,
- HTTPS-Upgrade-/Downgrade-Zusatzbeobachtung unter iOS.

Auflösung beim nächsten erreichbaren macOS-Zugriff:

1. `python scripts/devtools/TestFeedServer.py` im selben Netz starten.
2. Auf Simulator oder Gerät `http://<host>:8080/feeds/demo.xml` hinzufügen — kein Upgrade-Dialog, erfolgreiche Synchronisation, Chip auf Karte und Detail in Light/Dark prüfen.
3. `http://<host>:8080/redirect-loop` hinzufügen und synchronisieren — `/loop-stats` muss exakt 6 Zugriffe zeigen; der Feed trägt den Fehlerstatus.
4. HTTPS-Zusatzbeobachtung mit geeignetem öffentlichem Feed oder kontrolliertem TLS-Endpunkt durchführen.
5. iOS-/Xcode-Version, Build/Commit, Server-Log und Screenshots nachtragen.

**Festgelegter Auflösungsweg:** Der PR weist diesen fehlenden Nachweis ausdrücklich aus. Die Entscheidung liegt beim Anwender: manuelle iOS-Abnahme vor/nach dem Merge oder bewusster dokumentierter Verzicht. Ein Merge ist keine Behauptung, der iOS-Nachweis sei bereits erbracht.

## Mobile-UI-Nachweis

Der HTTP-Chip ist ein additives, nicht interaktives Label in eigener Zeile unter dem Health-Badge (Karte) bzw. im Detail-Header. Er folgt den Badge-Mustern der Design-Entwürfe (`design-draft/stitch_local_rss_feed_reader/feeds_health_status*/screen.png`), verwendet `AppThemeBinding` und wurde auf Windows-Handysize 390 × 844 pt in Light und Dark sichtgeprüft. Details stehen in `docs/help/anwendung/mobile-ui-design.md` im Abschnitt „HTTP-Transport-Markierung (issue-226)".

## Fehlgeschlagene Tests

Keine offenen fehlgeschlagenen Tests in den final ausgeführten automatisierten Lanes. Die einmalige vorherige `BrokenImage`-Kaskade wurde als UI-Timingproblem der Teststeuerung diagnostiziert und durch das explizite Warten auf das geschlossene Add-Sheet behoben; der finale Gesamtlauf danach ist 44/44 grün. Die externen Punkte `IOS-HTTPS-MANUAL-VERIFY` und der vorbestehende npm-Audit-Befund bleiben wie oben dokumentiert offen.
