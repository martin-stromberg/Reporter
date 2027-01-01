<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: HTTP-Feeds unter iOS sicher, transparent und HTTPS-bevorzugt (Issue #226)

Bestandsaufnahme des HTTP-Transports der Feed-Netzwerkzugriffe (Sync, Suche, Favicons, Artikelbilder, WebView-Subressourcen), des Feed-Health-/Meldungsmodells und der zugehörigen Tests, bezogen auf die übersetzte Anforderung in `requirement.md`. Stand: Commit `4120143` auf dem Task-Branch, keine Produktivcode-Änderungen.

## Zusammenfassung

**Vorhanden:**

- Ein zentraler gemeinsamer `HttpClient` (Singleton, 30-s-Timeout) in `MauiProgram.cs:93`, von allen vier Feed-Netzwerk-Services (`FeedSyncService`, `FeedSearchService`, `FeedIconService`, `ItemImageService`) per Konstruktor injiziert — der in der Anforderung angedachte zentrale Erweiterungspunkt existiert und wird einheitlich genutzt.
- `FeedSyncErrorKind.InsecureHttpBlocked` als persistierbarer Fehlerkategorie-Mechanismus inkl. Klassifikation (`Classify`), DB-Persistierung (`LastMessageKind`/`LastMessage` in `feeds`), lokalisierter UI-Aufbereitung (`FeedDetailViewModel.GetFeedMessage` + `AppResources.FeedErrorKind*`) und Anzeige über ein ActionSheet/DisplayAlert.
- Ein vollständig ausgebautes Health-/Meldungsmodell (`FeedHealth`, `FeedSyncErrorKind`, `FeedSyncWarningKind`, `FeedHealthUpdate`) mit EF-Migrationen, UI-Badges (`DataTrigger` auf `HealthStatus`) und Dark-Mode-konformer Umsetzung.
- Einzige bestehende HTTPS-Präferenz: schema-lose Eingaben werden in `FeedsViewModel.Search.cs` fest mit `https://` ergänzt.
- Redirects werden implizit gefolgt; `FeedSearchService` übernimmt die finale URL nach Redirects sogar als Ergebnis (`response.RequestMessage.RequestUri`).
- Bereits vorhandene Ressourcenlimits: 5-MB-Bild-Cap (`ItemImageService`), 2-s-Zeitbudget der Suche, 30-s-Client-Timeout (relevant für die #227-Abgrenzung).
- Regex-basierter `ArticleHtmlSanitizer` + statische CSP `img-src * data: blob:` im Artikel-WebView; Link-Navigation wird per `WebViewNavigationGuard` an den System-Browser delegiert.
- `NSAllowsArbitraryLoads = true` in iOS- **und** MacCatalyst-`Info.plist`; ATS-Review-Begründung in `docs/app-store-review.md`.
- Hermetische Testmuster: `FakeHttpMessageHandler` für alle Services, `StubFeedServer` (nur HTTP!) für E2E; Mobile-UI-Regeln in `docs/help/anwendung/mobile-ui-design.md` + AGENTS.md; iOS-Simulator-Nachweisweg über `scripts/iOS-Deployment.ps1`.

**Fehlend / nicht vorhanden:**

- Keinerlei explizites Redirect-/Schema-Verhalten — weder Upgrade-Folgen noch Downgrade-Ablehnung; das Verhalten ist plattformabhängiger .NET-Default. Kein `HttpMessageHandler`-Erweiterungspunkt.
- Kein Transportzustand am Feed (weder persistent noch abgeleitet): `Feed`/`FeedListItem`/EF-Entity haben keine Schema-/Transport-Eigenschaft.
- Kein `FeedSyncErrorKind`-Wert für Downgrade-Ablehnung, kein `FeedSyncWarningKind`-Wert für „erfolgreich, aber unverschlüsselt", keine UI-Kennzeichnung des Transports, keine zugehörigen `AppResources`-Keys.
- Keine HTTPS-Probe an irgendeiner Stelle (Hinzufügen, Suche, Sync).
- Keine Behandlung von WebView-Remote-Subressourcen jenseits der statischen CSP (`img-src *` erlaubt beliebiges Klartext-Laden); kein Schema-Bezug in Favicon-/Bild-Verarbeitung.
- Keine Tests zu Redirect-Matrix, Upgrades, Downgrades oder Transportzustand; der E2E-`StubFeedServer` kann nur HTTP (kein HTTPS-Endpunkt).

**Test-Ausgangszustand:** Beide Unit-Test-Lanes grün — 824/824 (Haupt-Lane) + 4/4 (OsInterface-Lane), 0 Fehlschläge, 0 übersprungen; Nachweis in [inventory/tests.md](inventory/tests.md). Die E2E-Suite wurde nicht ausgeführt (interaktive Windows-Desktop-Session und mehrminütiger MAUI-Build erforderlich) — über sie kann keine Aussage getroffen werden.

## Details

- [Datenmodell](inventory/models.md) — `Feed`, `FeedListItem`, `SyncLog`, EF-Entity/-Konfiguration, Migrationen
- [Logik](inventory/logic.md) — `FeedSyncService`, `FeedSearchService`, `FeedIconService`, `ItemImageService`, `FeedUrlValidator`, `ArticleHtmlBuilder`, `ArticleHtmlSanitizer`, `WebViewNavigationGuard`, ViewModels (Add/Edit), `MauiProgram`
- [Enums](inventory/enums.md) — `FeedSyncErrorKind`, `FeedSyncWarningKind`, `FeedHealth`, `FeedHealthUpdate`
- [Interfaces](inventory/interfaces.md) — `IFeedSyncService`, `IFeedSearchService`, `IFeedIconService`, `IItemImageService`, `IFeedRepository`
- [Querschnitt](inventory/querschnitt.md) — alle Verwendungsstellen des gemeinsamen `HttpClient` und schema-relevante Einzelstellen
- [UI, Lokalisierung, Plattform, Dokumentation](inventory/ui-und-plattform.md) — Feed-UI/Health-Anzeige, `AppResources`-Mechanismus, ATS-Konfiguration, Docs, E2E-/UI-Infrastruktur
- [Tests](inventory/tests.md) — Test-Ausgangszustand mit Nachweisen, Testklassen und Hilfsmethoden
