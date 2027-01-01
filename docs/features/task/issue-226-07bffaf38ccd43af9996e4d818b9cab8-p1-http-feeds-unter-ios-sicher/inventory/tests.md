<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Tests und Test-Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-06, ca. 17:59–18:10 UTC+1 (CET)
- Branch und Commit-ID: `task/issue-226-07bffaf38ccd43af9996e4d818b9cab8-p1-http-feeds-unter-ios-sicher`, Commit `41201433d39bdef468e1418b6465ef4013c86b25` („Backmerge from main to staging (#223)")
- Uncommittete Änderungen im getesteten Stand: keine Produktiv-/Testcode-Änderungen; lediglich das neue Verzeichnis `docs/features/task/issue-226-…/inventory/` (diese Bestandsaufnahme selbst) ist uncommittet — der getestete Code entspricht exakt dem Commit-Stand.
- Testumgebung und Runtime-/SDK-Versionen: Windows (lokale Entwicklungsmaschine), .NET SDK 11.0.100, Target Framework `net11.0` (Unit-Tests), xunit.v3 mit Microsoft.Testing.Platform
- Ermittelte Testsuiten und Quellen der Testbefehle:
  - **Unit-/Integrationstests** `src/Reporter.Tests` — Befehle aus `.github/workflows/pr-staging-ci.yml` (Z. 125/205/217): deterministische Lane `--filter-not-trait "Category=OsInterface"` plus separate OsInterface-Lane `--filter-trait "Category=OsInterface"` (Hinweis: lokal musste die Microsoft.Testing-Platform-Syntax `--report-trx` statt `--logger trx` verwendet werden).
  - **E2E-Tests** `src/Reporter.E2ETests` — über `scripts/Run-E2ETests.ps1` (FlaUI/UIA3, interaktive Windows-Desktop-Session erforderlich).

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit-Tests, Haupt-Lane | `dotnet test --configuration Release --filter-not-trait "Category=OsInterface" --report-trx --report-trx-filename inventory-baseline.trx` | `src/Reporter.Tests` | 0 | 824 | 0 | 0 | [Log](test-results/unittests-run.log), [TRX](test-results/inventory-baseline-main-lane.trx) |
| Unit-Tests, OsInterface-Lane | `dotnet test --configuration Release --report-trx --report-trx-filename inventory-baseline-osinterface.trx -- --filter-trait "Category=OsInterface"` | `src/Reporter.Tests` | 0 | 4 | 0 | 0 | [Log](test-results/unittests-osinterface-run.log), [TRX](test-results/inventory-baseline-osinterface.trx) |

Ein erster Versuch mit VSTest-Syntax (`--logger trx`) scheiterte mit Exit-Code 5 (Microsoft.Testing.Platform unterstützt `--logger` nicht) — Infrastruktur-/Aufruffehler ohne Testausführung, kein Testfehler (Log: `test-results/unittests-run.log` wurde danach durch den erfolgreichen Lauf überschrieben; der fehlgeschlagene Aufruf ist oben dokumentiert).

### Nachgewiesene bestehende Testfehler

Keine. Beide ausgeführten Lanes des Unit-/Integrationstest-Projekts bestanden vollständig (824 + 4 Tests, 0 Fehlschläge, 0 übersprungen).

### Testlücken und Ausführungsprobleme

- **E2E-Suite `src/Reporter.E2ETests` nicht ausgeführt.** Grund: erfordert eine interaktive Windows-Desktop-Session (UIA3 mit sichtbarem Fenster) sowie einen vorangehenden mehrminütigen Debug-Build der MAUI-Windows-App (`scripts/Run-E2ETests.ps1`); im Rahmen dieser Bestandsaufnahme zeitlich nicht durchführbar. Über die E2E-Tests kann daher keine Aussage zum Ausgangszustand getroffen werden.
- **iOS-/MacCatalyst-Tests existieren nicht** — es gibt keine plattformspezifische Testsuite; iOS-Nachweise sind manuell über `scripts/iOS-Deployment.ps1` (Simulator/Gerät, macOS erforderlich) vorgesehen.
- Tests zur Redirect-/Schema-Semantik existieren nicht (siehe Lücken in den Testklassen unten).

## Testklassen

### `FeedSyncServiceTests` (+ `_Concurrency`, `_DebugLog`, `_Tags`, `_TitleNormalization`)
Datei: `src/Reporter.Tests/FeedSyncServiceTests.cs` u. a.

Integrationstests gegen echte SQLite-Datenbanken (`TestDbContextFactory`) mit `new HttpClient(new FakeHttpMessageHandler(...))`. Auswahl relevanter Methoden:

- `SyncFeedAsync_ValidRss_CreatesItems_AndSetsHealthOk` — Happy-Path-Sync
- `SyncFeedAsync_Unreachable_KeepsItemsAndLogsError` — Netzwerkfehler → Error, Items bleiben
- `SyncFeedAsync_InvalidXml_SetsError` — Parse-Fehler
- `SyncFeedAsync_EmptyFeed_SetsWarning` / `SyncFeedAsync_EmptyFeed_PersistsWarningMessage` — Warning `NoItems` inkl. persistierter Meldung
- `SyncFeedAsync_NoNewItemsForThirtyDays_SetsWarning` / `_PersistsWarningMessage` — Warning `NoRecentItems`
- `SyncFeedAsync_SuccessAfterWarning_ClearsLastMessage` — `LastMessage(Kind)` wird bei Erfolg geleert
- `SyncFeedAsync_ErrorAfterWarning_OverwritesLastMessage` — Überschreibverhalten der Meldung
- `SyncFeedAsync_WhenOffline_ReturnsErrorWithoutHealthChange` / `SyncAllAsync_WhenOffline_...` — Offline-Pfade
- `SyncFeedAsync_MissingFavicon_BackfillsFromFeedAuthority` / `_ExistingFavicon_SkipsLookup` / `_FaviconLookupFails_SyncStillSucceeds` — Favicon-Backfill-Isolation
- Benachrichtigungs-, Keyword-Filter-, Tombstone- und Titel-Tests

**Keine Tests zu Redirects, Schema-Upgrade/Downgrade oder Transportzustand.**

### `FeedSyncErrorKindTests`
Datei: `src/Reporter.Tests/FeedSyncErrorKindTests.cs`

- `Classify_HttpRequestExceptionOnHttpUrl_ReturnsInsecureHttpBlocked` — bestehender InsecureHttpBlocked-Pfad
- `Classify_HttpRequestExceptionWithStatusCode_ReturnsHttpStatus` / `_OnHttpUrl_ReturnsHttpStatus` / `_WithoutStatusCode_ReturnsNetwork` / `Classify_XmlException_ReturnsParse`

### `FeedSearchServiceTests`
Datei: `src/Reporter.Tests/FeedSearchServiceTests.cs`

Mit eigenem Router-Helfer (`On(urlContains, content/status)`, Z. 447/461) über `FakeHttpMessageHandler`:

- `SearchAsync_WhenQueryIsFeedDocumentAfterRedirect_ReturnsFinalUrl` — **einzig vorhandener Redirect-bezogener Test**: die finale URL nach Weiterleitung wird als Ergebnis übernommen
- `SearchAsync_WhenStandardPathRespondsAfterRedirect_ReturnsFinalUrl` — dto. für Pfad-Probes
- Verzeichnis-Mapping, Sortierung, Dedup, Fallbacks, Timeout, Cancellation
- **Kein Test unterscheidet http/https oder Downgrade-Verhalten; Redirects werden im Fake ohne Schema-Semantik simuliert.**

### `FeedIconServiceTests`
Datei: `src/Reporter.Tests/FeedIconServiceTests.cs` — Link-Tag-Parsing, relative URLs, `/favicon.ico`-Fallback, Fehlerisolation, Cancellation.

### `ItemImageServiceTests`
Datei: `src/Reporter.Tests/ItemImageServiceTests.cs` — Kandidatenpriorität (enclosure/media:rss/itunes/img-src), relative Auflösung, Download mit Content-Type-/Größen-Limits (5 MB), Fehler → `null`.

### `ServiceCollectionTests`
Datei: `src/Reporter.Tests/ServiceCollectionTests.cs` — DI-Auflösung inkl. `AddReporterServices_ResolvesFeedSearchService`/`_ResolvesFeedSyncService` (prüft die Registrierungsstruktur, relevant bei Änderungen an `MauiProgram`).

### `FeedsViewModelTests` / `FeedDetailViewModelTests`
Dateien: `src/Reporter.Tests/FeedsViewModelTests.cs`, `FeedDetailViewModelTests.cs` — ViewModel-Tests mit Fakes (`FakeFeedSyncService`, `FakeFeedSearchService`, `FakeFeedIconService` u. a.); abgedeckt u. a. Add-Flows, Duplikate, Edit, `GetFeedMessage`-Mapping.

### `ArticleHtmlBuilderTests` / `ArticleHtmlSanitizerTests` / `WebViewNavigationGuardTests`
Statische HTML-/CSP-/Sanitizer-/Guard-Tests.

### E2E: `SmokeTests`, `FeedDetailTests`, `ArticleImageTests` u. a.
Dateien: `src/Reporter.E2ETests/` — Windows-UI-Tests gegen `StubFeedServer` (nur http). `FeedDbAssertions` erlaubt DB-seitige Prüfung persistierter Feed-Felder.

## Hilfsmethoden

### `FakeHttpMessageHandler`
Datei: `src/Reporter.Tests/FakeHttpMessageHandler.cs` — konfigurierbarer `HttpMessageHandler` (sync/async Response-Factory); Basis aller HTTP-abhängigen Unit-Tests.

### `TestFeedXml`
Datei: `src/Reporter.Tests/TestFeedXml.cs` — erzeugt RSS-2.0-, Atom-1.0- und Atom-0.3-Dokumente inkl. WDR-Namespace-Tags.

### `TestHttpResponses`
Datei: `src/Reporter.Tests/TestHttpResponses.cs` — vorgefertigte `HttpResponseMessage`-Builder (`Png(byte[])`).

### `TestDbContextFactory` / `TestContentDbContextFactory` / `TestDataSeeder`
Dateien: `src/Reporter.Tests/TestDbContextFactory*.cs`, `TestDataSeeder.cs` — isolierte SQLite-Datenbanken pro Test inkl. Migration.

### `StubFeedServer` (E2E)
Datei: `src/Reporter.E2ETests/StubFeedServer.cs` — in-prozessiger Kestrel-Server (`http://127.0.0.1:{port}`) mit Feed-Dokumenten, Verzeichnis-Endpunkt, Autodiscovery-Sites, Bildern und externem Link-Ziel; **kein HTTPS** — als HTTP-only-Testserver für Klartext-Szenarien direkt nutzbar, für HTTPS-Upgrade-Szenarien müsste er erweitert werden.

### `TestClassificationConventionTests`
Datei: `src/Reporter.Tests/TestClassificationConventionTests.cs` — Konventionstest zur Test-Kategorisierung (OsInterface/Flaky-Traits).
