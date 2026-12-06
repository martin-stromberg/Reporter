<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Querschnitt — gemeinsamer HttpClient und Netzwerkzugriffe

Die Anforderung ändert eine projektweite Konvention: den zentral registrierten gemeinsamen `HttpClient` und dessen Redirect-/Schema-Verhalten. Alle HTTP-Zugriffe der App laufen über diesen einen Client — es gibt keine weiteren `HttpClient`-Instanzen im Produktivcode (Volltextsuche über `src/`, Stand Commit `4120143`).

## Zentrale Registrierung

### `src/Reporter/MauiProgram.cs:93`

Aktuelle Umsetzung: `.AddSingleton<HttpClient>(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(30) })` — ein Singleton ohne expliziten `HttpMessageHandler`, ohne Redirect-/Schema-Konfiguration; es gelten die Plattform-Defaults (unter iOS/MacCatalyst `NSUrlSessionHandler`, unter Windows `SocketsHttpHandler`/`WinHttpHandler`, je nach MAUI-Version — Redirects werden standardmäßig gefolgt, HTTPS→HTTP-Downgrades sind nicht explizit geregelt).
Zugehörige Funktion: Dependency-Injection-Grundlage aller Netzwerk-Services.

## Verwendungsstellen des gemeinsamen HttpClient

### `src/Reporter.Core/Services/FeedSyncService.cs:195`

Aktuelle Umsetzung: `_httpClient.GetStreamAsync(feed.Url, cancellationToken)` — lädt das Feed-XML exakt mit der gespeicherten URL; Redirects werden implizit gefolgt, die finale URL/Schema wird nicht ausgewertet.
Zugehörige Funktion: Feed-Synchronisation (manuell, automatisch, Hintergrundabruf `BackgroundRefreshService`/`ScheduledSyncRunner`).

### `src/Reporter.Core/Services/FeedSearchService.cs:116`

Aktuelle Umsetzung: `_httpClient.GetAsync(requestUri, …)` — Verzeichnis-Abfrage gegen `https://feedsearch.dev/api/v1/search` (Default) bzw. `REPORTER_FEEDSEARCH_ENDPOINT`-Override (nur http/https zulässig, validiert in `MauiProgram.ResolveFeedSearchEndpoint` Z. 150–157).
Zugehörige Funktion: Feed-Suche (Verzeichnis).

### `src/Reporter.Core/Services/FeedSearchService.cs:172`

Aktuelle Umsetzung: `_httpClient.SendAsync(request, …)` mit `Accept: text/html` — Autodiscovery auf der eingegebenen URL; die finale URL nach Redirects (`response.RequestMessage.RequestUri`) wird als Basis und als `FeedUrl` übernommen.
Zugehörige Funktion: Feed-Suche (Autodiscovery).

### `src/Reporter.Core/Services/FeedSearchService.cs:230`

Aktuelle Umsetzung: `_httpClient.GetAsync(candidate, …)` — Probes der Standard-Feed-Pfade (`/feed`, `/rss` usw.) gegen den Origin; Redirects implizit.
Zugehörige Funktion: Feed-Suche (Autodiscovery-Probe).

### `src/Reporter.Core/Services/FeedIconService.cs:55`

Aktuelle Umsetzung: `_httpClient.SendAsync(request, …)` mit `Accept: text/html` — lädt die Website zur Extraktion der Icon-Link-Tags; Redirect-Basis (`response.RequestMessage.RequestUri`) wird für relative Icon-URLs verwendet.
Zugehörige Funktion: Favicon-Ermittlung (beim Hinzufügen und als Backfill im Sync).

### `src/Reporter.Core/Services/FeedIconService.cs:146`

Aktuelle Umsetzung: `_httpClient.GetAsync(iconUri, …)` — Verifikation jedes Favicon-Kandidaten inkl. `/favicon.ico`-Fallback.
Zugehörige Funktion: Favicon-Ermittlung.

### `src/Reporter.Core/Services/ItemImageService.cs:64`

Aktuelle Umsetzung: `_httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, …)` — Artikelbild-Download, nur `image/*` mit 5-MB-Cap.
Zugehörige Funktion: Artikelbild-Abruf während des Syncs.

## Netzwerkzugriffe außerhalb des HttpClient

### `src/Reporter/Views/ArticleDetailPage.xaml:331-339` — WebView-Subressourcen

Aktuelle Umsetzung: Das Artikel-WebView lädt `<img>`-Remote-Ressourcen direkt durch die WebView-Engine (kein `HttpClient`, kein Guard); allein die CSP `img-src * data: blob:` (generiert in `src/Reporter.Core/Services/ArticleHtmlBuilder.cs:38`) und der regexbasierte `ArticleHtmlSanitizer` begrenzen das Verhalten. Link-Navigation wird über `WebViewNavigationGuard` in `ArticleDetailPage.xaml.cs:72-80` abgefangen und an den System-Browser delegiert — Subressourcen sind davon nicht betroffen.
Zugehörige Funktion: Artikeldarstellung.

## Schema-bezogene Einzelstellen (keine HttpClient-Verwendung, aber fachlich relevant)

### `src/Reporter.Core/ViewModels/FeedsViewModel.Search.cs:223-230`

Aktuelle Umsetzung: `TryNormalizeDomainUrl` ergänzt bei schema-loser Eingabe fest `https://` — die einzige bestehende HTTPS-Präferenz der App.
Zugehörige Funktion: Feed hinzufügen/suchen.

### `src/Reporter.Core/Services/FeedSyncErrorKind.cs:57-61`

Aktuelle Umsetzung: `Classify` prüft `feedUri.Scheme == Uri.UriSchemeHttp`, um `InsecureHttpBlocked` von `Network` zu unterscheiden.
Zugehörige Funktion: Fehlerklassifikation des Syncs.

### `src/Reporter.Core/Services/FeedUrlValidator.cs:16-20`, `ItemImageService.cs:58-62/180-208`, `FeedIconService.cs:43-46/134-137`, `FeedSearchService.cs:197-198`

Aktuelle Umsetzung: alles reine Scheme-Whitelist-Prüfungen (http/https zulässig), keine Präferenz oder Upgrade-Logik.

## Testinfrastruktur mit eigenem HttpClient (Referenzmuster)

### `src/Reporter.Tests/FakeHttpMessageHandler.cs`

Handgeschriebener `HttpMessageHandler`-Fake mit Response-Factory; Tests instanziieren `new HttpClient(new FakeHttpMessageHandler(...))` selbst — die Services sind damit vollständig hermetisch testbar, ohne die DI-Registrierung zu ändern. Verwendet u. a. in `FeedSyncServiceTests`, `FeedSearchServiceTests` (eigener `StubRouter`-Helfer, Z. 447/461), `FeedIconServiceTests`, `ItemImageServiceTests`.

### `src/Reporter.E2ETests/StubFeedServer.cs`

In-prozessiger Kestrel-Stub (`http://127.0.0.1:{port}`) für die E2E-Suite: Feed-Dokumente, Verzeichnis-Endpunkt, Autodiscovery-Sites, Bilder. **Läuft ausschließlich über unverschlüsseltes http** — die E2E-Hermetik hängt damit von funktionierendem Klartext-HTTP ab.
